using System;

namespace Valyrian.Types.Methods;

public static class TypeMethodDispatcher
{
    public static bool TryExecute(IValyrianType target, string methodName, object?[] args, out object? result)
    {
        result = null;

        if (target == null)
            throw new NullReferenceException("Cannot call a method on a null/void reference.");

        // Redirection selon le type concret de l'objet
        return target switch
        {
            StringType strInst => StringMethods.TryExecuteMethod(strInst, methodName, args, out result),
            IntegerType intInst => IntegerMethods.TryExecuteMethod(intInst, methodName, args, out result),
            FloatType fltInst => FloatMethods.TryExecuteMethod(fltInst, methodName, args, out result),
            BooleanType boolInst => BooleanMethods.TryExecuteMethod(boolInst, methodName, args, out result),
            InstanceType instInst => InstanceMethods.TryExecuteMethod(instInst, methodName, args, out result),
            ListType listInst => ListMethods.TryExecuteMethod(listInst, methodName, args, out result),
            TupleType tuplInst => TupleMethods.TryExecuteMethod(tuplInst, methodName, args, out result),
            DictionaryType dictInst => DictionaryMethods.TryExecuteMethod(dictInst, methodName, args, out result),
            _ => false
        };
    }
}