# FernetModule

`FernetModule` encrypts and decrypts Fernet-compatible tokens.

| Member | Description |
|---|---|
| `encrypt(key, text)` | Encrypt text |
| `decrypt(key, token)` | Decrypt a token |

The key must be 32 bytes encoded as base64url.

```text
strg key = "<32-byte-base64url-key>"
strg token = FernetModule.encrypt(key, "secret")
strg text = FernetModule.decrypt(key, token)
```
