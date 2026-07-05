using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// Python 比较操作符
    /// </summary>
    internal enum PyCompareOp
    {
        /// <summary>
        /// 小于
        /// </summary>
        LT = 0,
        /// <summary>
        /// 小于等于
        /// </summary>
        LE = 1,
        /// <summary>
        /// 等于
        /// </summary>
        EQ = 2,
        /// <summary>
        /// 不等于
        /// </summary>
        NE = 3,
        /// <summary>
        /// 大于
        /// </summary>
        GT = 4,
        /// <summary>
        /// 大于等于
        /// </summary>
        GE = 5
    }

    /// <summary>
    /// null 运算符
    /// </summary>
    internal class NullOperator : PyObject
    {
        private NullOperator() { }
    }

    /// <summary>
    /// Python 类型
    /// </summary>
    public class PyType : PyObject
    {
        internal PyType(BorrowedReference Reference) : base(Reference) { }
        internal PyType(in StrongReference Reference) : base(Reference) { }

    }

    /// <summary>
    /// 类型映射
    /// </summary>
    internal class PyTypeMap
    {
        public static PyObject Builtins;

        public static PyObject None;
        public static PyObject True;
        public static PyObject False;

        /// <summary>
        /// Python 模块类型
        /// </summary>
        public static PyType PyModuleType;
        /// <summary>
        /// Python None 类型
        /// </summary>
        public static PyType PyNoneType;
        /// <summary>
        /// Python 字符串类型
        /// </summary>
        public static PyType PyStringType;
        /// <summary>
        /// Python 整数类型
        /// </summary>
        public static PyType PyIntType;
        /// <summary>
        /// Python 浮点数类型
        /// </summary>
        public static PyType PyFlotType;
        /// <summary>
        /// Python 字典类型
        /// </summary>
        public static PyType PyDictType;
        /// <summary>
        /// Python 列表类型
        /// </summary>
        public static PyType PyListType;
        /// <summary>
        /// Python 集合类型
        /// </summary>
        public static PyType PySetType;
        /// <summary>
        /// Python 元组类型
        /// </summary>
        public static PyType PyTupleType;
        /// <summary>
        /// Python 布尔类型
        /// </summary>
        public static PyType PyBoolType;

        // 双向映射表
        private static readonly Dictionary<PyType, Type> PyToClr = new();
        private static readonly Dictionary<Type, PyType> ClrToPy = new();

        internal static void Initialize()
        {
            Builtins = Runtime.PyImport_ImportModule(Runtime._PythonVersion.Major >= 3 ? "builtins" : "__builtin__").Obj;
            if (Builtins.IsNull) throw new Exception($"未找到模块 builtins");

            None = Builtins.GetAttr("None");
            True = Builtins.GetAttr("True");
            False = Builtins.GetAttr("False");

            // ========== 初始化类型对象
            PyModuleType = Builtins.PyType;
            PyNoneType = None.PyType;

            PyListType = new PyType(Builtins.GetAttr("list").Steal());
            PyDictType = new PyType(Builtins.GetAttr("dict").Steal());
            PySetType = new PyType(Builtins.GetAttr("set").Steal());
            PyTupleType = new PyType(Builtins.GetAttr("tuple").Steal());

            PyBoolType = new PyType(Builtins.GetAttr("bool").Steal());
            PyStringType = new PyType(Builtins.GetAttr("str").Steal());

            PyIntType = new PyType(Builtins.GetAttr("int").Steal());
            PyFlotType = new PyType(Builtins.GetAttr("float").Steal());

            // ========== 初始化映射
            Register(PyListType, typeof(List<>));
            Register(PyDictType, typeof(Dictionary<,>));
            Register(PySetType, typeof(HashSet<>));
            Register(PyTupleType, typeof(Tuple<>));

            Register(PyBoolType, typeof(bool));
            Register(PyStringType, typeof(string));
            Register(PyIntType, typeof(int));
            Register(PyFlotType, typeof(float));

            // 其他类型

        }

        /// <summary>
        /// 注册类型映射
        /// </summary>
        /// <param name="pyType"></param>
        /// <param name="clrType"></param>
        private static void Register(PyType pyType, Type clrType)
        {
            PyToClr[pyType] = clrType;
            ClrToPy[clrType] = pyType;
        }

        /// <summary>
        /// 将 Python 类型映射为 CLR 托管类型
        /// </summary>
        /// <param name="pyType">Python 类型对象</param>
        /// <param name="genericArgs">泛型参数，如果不提供则返回未具体化的泛型类型</param>
        /// <returns>对应的 CLR 托管类型</returns>
        public static Type MapManagedType(PyType pyType, params Type[] genericArgs)
        {
            if (!PyToClr.TryGetValue(pyType, out var clrType)) return typeof(object);

            if (clrType.IsGenericTypeDefinition && genericArgs.Length > 0)
            {
                return clrType.MakeGenericType(genericArgs);
            }

            return clrType;
        }

        /// <summary>
        /// 将托管类型映射为 Python 类型
        /// </summary>
        /// <returns>找不到映射返回 null</returns>
        public static PyType MapPythonType(Type clrType)
        {
            if (clrType.IsGenericType)
            {
                var def = clrType.GetGenericTypeDefinition();
                if (ClrToPy.TryGetValue(def, out var pyType)) return pyType;
            }

            if (ClrToPy.TryGetValue(clrType, out var type)) return type;

            return null;
        }

        /// <summary>
        /// 创建泛型实例
        /// </summary>
        public static object CreateGenericInstance(PyObject pyObj, Type targetType)
        {
            if (!targetType.IsGenericTypeDefinition) return Activator.CreateInstance(targetType);

            if (pyObj.IsType(PyDictType))
            {
                //return Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(object), typeof(object)));
                var dict = new PyDict(pyObj);
                if (dict.Length() == 0) return Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(object), typeof(object)));

                var first = dict.Items().First();
                var keyType = first[0].GetManagedType() ?? typeof(object);
                //var valueType = first[1].GetManagedType() ?? typeof(object);
                var valueType = typeof(object);
                return Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(keyType, valueType));
            }

            if (pyObj.IsType(PyListType))
            {
                return Activator.CreateInstance(typeof(List<>).MakeGenericType(typeof(object)));
                var list = new PyList(pyObj);
                if (list.Length() == 0) return Activator.CreateInstance(typeof(List<>).MakeGenericType(typeof(object)));

                var firstType = list.First().GetManagedType() ?? typeof(object);
                return Activator.CreateInstance(typeof(List<>).MakeGenericType(firstType));
            }

            // 其他泛型类型
            return Activator.CreateInstance(targetType);
        }

    }


    /// <summary>
    /// 对象转换
    /// </summary>
    internal class PyConverter
    {
        /// <summary>
        /// 将托管对象转换为 Python 对象
        /// </summary>
        /// <param name="Value"></param>
        /// <returns></returns>
        public static PyObject ToPythonValue(object Value)
        {
            if (Value is null) return PyTypeMap.None;
            Type ObjType = Value?.GetType();

            if (Value is PyType pyType) return PyTypeMap.MapPythonType(ObjType);
            if (Value is PyObject Obj) return Obj;

            // 匿名对象
            if (ObjType.IsGenericType && ObjType.Name.StartsWith("<>f__AnonymousType"))
            {
                return new PyDict(Value);
            }

            // 字典
            if (Value is IDictionary dict)
            {
                return new PyDict(dict);
            }

            // 数组列表
            if (Value is IList Iterable_List && ObjType.IsGenericType && ObjType.GetGenericTypeDefinition() == typeof(List<>))
            {
                return new PyList(Iterable_List.Cast<object>().ToArray());
            }

            if (Value is Array Iterable_Array)
            {
                var ElementType = ObjType.GetElementType();
                return new PyList(Iterable_Array.Cast<object>().ToArray());
            }

            // 元组
            if (ObjType.FullName.StartsWith("System.Tuple"))
            {
                var Items = ObjType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    //.Where(p => p.Name.StartsWith("Item"))
                    //.OrderBy(p => p.Name)
                    .Select(p => p.GetValue(Value))
                    .ToArray();
                return new PyTuple(Items);
            }

            if (ObjType.FullName.StartsWith("System.ValueTuple"))
            {
                var Items = ObjType.GetFields(BindingFlags.Instance | BindingFlags.Public)
                    //.OrderBy(f => f.Name)
                    .Select(f => f.GetValue(Value)).ToArray();
                return new PyTuple(Items);
            }

            // 值类型
            switch (System.Type.GetTypeCode(Value.GetType()))
            {
                case TypeCode.Boolean:
                    if ((bool)Value) return PyTypeMap.True; else return PyTypeMap.False;

                case TypeCode.String:
                    return new PyString((string)Value);

                case TypeCode.Int16:
                    return new PyInt((short)Value);
                case TypeCode.Int32:
                    return new PyInt((int)Value);
                case TypeCode.Int64:
                    return new PyInt((long)Value);

                case TypeCode.UInt16:
                    return new PyInt((ushort)Value);
                case TypeCode.UInt32:
                    return new PyFloat((uint)Value);
                case TypeCode.UInt64:
                    return new PyFloat((ulong)Value);

                case TypeCode.Single:
                    return new PyFloat((float)Value);
                case TypeCode.Double:
                    return new PyFloat((double)Value);

                default:
                    return PyTypeMap.None;
            }

        }

        /// <summary>
        /// 迭代次数
        /// </summary>
        private static int IterCount = 0;

        /// <summary>
        /// 将 Python 对象转换为托管对象
        /// </summary>
        /// <param name="Value"></param>
        /// <param name="Type"></param>
        /// <param name="Result"></param>
        /// <returns></returns>
        public static bool ToManagedValue(PyObject Value, Type Type, out object Result)
        {
            IterCount++;
            try
            {
                // 无法匹配时，避免无限递归导致 StackOverflow
                if (IterCount > 32) throw new OverflowException($"堆栈溢出 {IterCount}，对象转换失败 {Value.ToString()}");

                Result = null;
                if (Value.IsNone) return true;
                if (Value is PyType pyType)
                {
                    Result = PyTypeMap.MapManagedType(pyType);
                    return true;
                }

                // 如果是模块对象，返回自身
                if (Value.IsType(PyTypeMap.PyModuleType))
                {
                    //Result = Value;
                    return true;
                }

                // 字典
                if (Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
                {
                    var pyDict = new PyDict(Value); // 不要释放！
                    var dict = (IDictionary)PyTypeMap.CreateGenericInstance(pyDict, Type);

                    // 从类型实例中获取泛型参数
                    var genericArgs = dict.GetType().GetGenericArguments();
                    var keyType = genericArgs[0];
                    var valueType = genericArgs[1];

                    foreach (var kv in pyDict.Items())
                    {
                        ToManagedValue(kv[0], keyType, out var key);
                        ToManagedValue(kv[1], valueType, out var val);
                        dict.Add(key, val);
                    }

                    Result = dict;
                    return true;
                }

                // 数组列表
                if (Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(List<>))
                {
                    var pyList = new PyList(Value);
                    var list = (IList)PyTypeMap.CreateGenericInstance(pyList, Type);
                    var genericArgs = list.GetType().GetGenericArguments();
                    var elementType = genericArgs[0];

                    foreach (var item in pyList)
                    {
                        ToManagedValue(item, elementType, out var elem);
                        list.Add(elem);
                        item.Dispose();
                    }

                    Result = list;
                    return true;
                }

                if (Type.IsArray)
                {
                    var pyList = new PyList(Value);
                    var elementType = Type.GetElementType();
                    var list = new List<object>();

                    foreach (var item in pyList)
                    {
                        ToManagedValue(item, elementType, out var elem);
                        list.Add(elem);
                        item.Dispose();
                    }

                    var array = Array.CreateInstance(elementType, list.Count);
                    for (int i = 0; i < list.Count; i++) array.SetValue(list[i], i);

                    Result = array;
                    return true;
                }

                // 元组
                if (Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(Tuple<>))
                {
                    var tuple = new PyTuple(Value);
                    if (tuple.Length() == 0)
                    {
                        //Result = ValueTuple.Create();
                        //throw new NotImplementedException("Framework 4.7 以下不支持空元组");
                        Result = null;
                        return true;
                    }
                
                    var elementTypes = tuple.Select(x => x.GetManagedType()).ToArray();
                    var tupleType = Type.GetType($"System.Tuple`{elementTypes.Length}").MakeGenericType(elementTypes);
                    var elements = tuple.Select(x => x.As(elementTypes[tuple.Index(x)])).ToArray();

                    Result = Activator.CreateInstance(tupleType, elements);
                    return true;
                }

                switch (Type.GetTypeCode(Type))
                {
                    case TypeCode.Boolean:
                        Result = Value.Ref == PyTypeMap.True.Ref;
                        return true;

                    case TypeCode.String:
                        Result = Value.ToString();
                        return true;

                    case TypeCode.Int16:
                        Result = (short)Runtime.PyLong_AsSignedSize_t(Value.Ref);
                        return true;
                    case TypeCode.Int32:
                        Result = Runtime._PythonVersion.Major >= 3 ? (int)Runtime.PyLong_AsSignedSize_t(Value.Ref) : (int)Runtime.PyLong_AsLongLong(Value.Ref);
                        return true;
                    case TypeCode.Int64:
                        bool Is32Bit = IntPtr.Size == 4;
                        Result = Is32Bit ? (long)Runtime.PyLong_AsLongLong(Value.Ref) : (long)Runtime.PyLong_AsSignedSize_t(Value.Ref);
                        return true;

                    case TypeCode.UInt16:
                        Result = (ushort)Runtime.PyLong_AsSignedSize_t(Value.Ref);
                        return true;
                    case TypeCode.UInt32:
                        Result = Runtime._PythonVersion.Major >= 3 ? (uint)Runtime.PyLong_AsUnsignedSize_t(Value.Ref) : (uint)Runtime.PyLong_AsSignedSize_t(Value.Ref);
                        return true;
                    case TypeCode.UInt64:
                        Result = (ulong)Runtime.PyLong_AsUnsignedLongLong(Value.Ref);
                        return true;

                    case TypeCode.Single:
                        Result = (float)Runtime.PyFloat_AsDouble(Value.Ref);
                        return true;
                    case TypeCode.Double:
                        Result = Runtime.PyFloat_AsDouble(Value.Ref);
                        return true;

                    case TypeCode.Byte:
                        break;
                    case TypeCode.Char:
                        break;
                    case TypeCode.DateTime:
                        break;
                    case TypeCode.DBNull:
                        break;
                    case TypeCode.Decimal:
                        break;
                    case TypeCode.Empty:
                        break;
                    case TypeCode.Object:
                        if (!ToManagedValue(Value, Value.GetManagedType(), out Result))
                        {
                            Result = Value.ToString();
                        }
                        return true;
                    case TypeCode.SByte:
                        break;

                    default:
                        break;
                }

                return false;
            }
            finally
            {
                IterCount--;
            }
        }

    }

    /// <summary>
    /// 托管对象扩展方法
    /// </summary>
    public static class ManagedObjectExtension
    {
        /// <summary>
        /// 转为 Python 对象
        /// </summary>
        /// <param name="Obj"></param>
        /// <returns></returns>
        public static PyObject ToPython(this object Obj)
        {
            if (Obj is null) return PyTypeMap.None;
            return PyConverter.ToPythonValue(Obj);
        }

    }

}
