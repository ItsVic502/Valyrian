namespace Valyrian.Runtime.Interop.Python;

/// <summary>
/// The Python side of the bridge. It runs as a long-lived child process, reads one JSON request
/// per line on stdin and answers with one JSON line on the real stdout. Anything the user's Python
/// code prints is forwarded as {"event": ...} lines so it can never corrupt the protocol.
/// </summary>
internal static class PythonWorkerScript
{
    public const string Source = """
import sys, io, json, math, base64, traceback, importlib

_out = sys.stdout
_in = sys.stdin
try:
    _out.reconfigure(encoding="utf-8", newline="\n")
    _in.reconfigure(encoding="utf-8")
except Exception:
    pass


def _send(obj):
    _out.write(json.dumps(obj, ensure_ascii=True) + "\n")
    _out.flush()


class _Stream(io.TextIOBase):
    def __init__(self, kind):
        self._kind = kind

    def writable(self):
        return True

    def write(self, s):
        if s:
            _send({"event": self._kind, "data": str(s)})
        return len(s)

    def flush(self):
        pass


sys.stdout = _Stream("stdout")
sys.stderr = _Stream("stderr")
sys.stdin = io.StringIO("")

_handles = {}
_counter = [0]
_globals = {"__name__": "__valyrian__"}


def _short_repr(o):
    try:
        r = repr(o)
    except Exception:
        r = "<unrepresentable " + type(o).__name__ + ">"
    return r if len(r) <= 200 else r[:197] + "..."


def _type_name(o):
    t = type(o)
    return t.__qualname__ if t.__module__ == "builtins" else t.__module__ + "." + t.__qualname__


def _make_ref(o):
    _counter[0] += 1
    h = _counter[0]
    _handles[h] = o
    return {"__vy_ref__": h, "type": _type_name(o), "repr": _short_repr(o), "callable": callable(o)}


def _enc(o, depth=0):
    if o is None or isinstance(o, (bool, str)):
        return o
    if isinstance(o, int):
        return int(o)
    if isinstance(o, float):
        if math.isfinite(o):
            return float(o)
        return {"__vy_float__": "nan" if math.isnan(o) else ("inf" if o > 0 else "-inf")}
    if depth > 40:
        return _make_ref(o)
    if isinstance(o, (bytes, bytearray)):
        return {"__vy_bytes__": base64.b64encode(bytes(o)).decode("ascii")}
    # Containers are copied only when they are the exact built-in type. Subclasses
    # (Counter, OrderedDict, defaultdict, namedtuple...) carry behaviour, so they stay references.
    t = type(o)
    if t is tuple:
        return {"__vy_tuple__": [_enc(x, depth + 1) for x in o]}
    if t in (list, set, frozenset):
        return [_enc(x, depth + 1) for x in o]
    if t is dict:
        return {str(k): _enc(v, depth + 1) for k, v in o.items()}
    return _make_ref(o)


def _dec(x):
    if isinstance(x, list):
        return [_dec(i) for i in x]
    if isinstance(x, dict):
        if "__vy_ref__" in x:
            return _handles[x["__vy_ref__"]]
        if "__vy_tuple__" in x:
            return tuple(_dec(i) for i in x["__vy_tuple__"])
        if "__vy_bytes__" in x:
            return base64.b64decode(x["__vy_bytes__"])
        if "__vy_float__" in x:
            return float(x["__vy_float__"])
        return {k: _dec(v) for k, v in x.items()}
    return x


def _handle(req):
    op = req["op"]
    if op == "ping":
        return sys.version
    if op == "import":
        return _make_ref(importlib.import_module(req["name"]))
    if op == "eval":
        return _enc(eval(req["code"], _globals))
    if op == "exec":
        exec(req["code"], _globals)
        return None
    if op == "setglobal":
        _globals[req["name"]] = _dec(req["value"])
        return None
    if op == "getglobal":
        return _enc(_globals[req["name"]])
    if op == "addpath":
        if req["path"] not in sys.path:
            sys.path.insert(0, req["path"])
        return None

    target = _handles[req["ref"]]
    args = [_dec(a) for a in req.get("args", [])]
    kwargs = {k: _dec(v) for k, v in (req.get("kwargs") or {}).items()}

    if op == "call":
        return _enc(target(*args, **kwargs))
    if op == "callmethod":
        return _enc(getattr(target, req["name"])(*args, **kwargs))
    if op == "getattr":
        return _enc(getattr(target, req["name"]))
    if op == "setattr":
        setattr(target, req["name"], _dec(req["value"]))
        return None
    if op == "getitem":
        return _enc(target[_dec(req["key"])])
    if op == "setitem":
        target[_dec(req["key"])] = _dec(req["value"])
        return None
    if op == "len":
        return len(target)
    if op == "str":
        return str(target)
    if op == "iter":
        return [_enc(x) for x in target]
    if op == "release":
        _handles.pop(req["ref"], None)
        return None
    raise ValueError("unknown operation: " + str(op))


for _line in _in:
    _line = _line.strip()
    if not _line:
        continue
    _rid = None
    try:
        _req = json.loads(_line)
        _rid = _req.get("id")
        _value = _handle(_req)
        _send({"id": _rid, "ok": True, "value": _value})
    except BaseException as _e:
        _send({"id": _rid, "ok": False,
               "error": type(_e).__name__ + ": " + str(_e),
               "traceback": traceback.format_exc()})
""";
}
