using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Dynamic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// Python 对象 Json 转换器
    /// </summary>
    internal class PyObjectConverter : JsonConverter<PyObject>
    {
        public override void WriteJson(JsonWriter writer, PyObject value, JsonSerializer serializer)
        {
            PyConverter.ToManagedValue(value, value.GetManagedType(), out var Result);
            serializer.Serialize(writer, Result);
        }

        public override PyObject ReadJson(JsonReader reader, Type objectType, PyObject existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            throw new NotImplementedException();
            var obj = serializer.Deserialize(reader);
            return obj.ToPython();
        }
    }

    [JsonConverter(typeof(PyObjectConverter))]
    public partial class PyObject : DynamicObject, IDisposable
    {
        public IntPtr Pointer;
        internal BorrowedReference Ref => new(Pointer);
        /// <summary>
        /// 是否空指针
        /// </summary>
        public bool IsNull => Pointer == IntPtr.Zero;
        /// <summary>
        /// 是否空值
        /// </summary>
        public bool IsNone => Pointer == PyTypeMap.None.Pointer;
        /// <summary>
        /// 是否已释放
        /// </summary>
        public bool IsDisposed => IsNull;
        /// <summary>
        /// Python 类型
        /// </summary>
        public PyType PyType => new PyType(Runtime.PyObject_Type(Ref).ToBorrowRef());
        /// <summary>
        /// 空值对象
        /// </summary>
        public static PyObject None => PyTypeMap.None;

        internal PyObject() { }

        internal PyObject(BorrowedReference Reference)
        {
            //if (Reference.IsNull) throw new ArgumentNullException(nameof(BorrowedReference), "指针不能为空");
            Pointer = Reference.Pointer;
        }

        internal PyObject(StrongReference Reference)
        {
            //if (Reference.IsNull) throw new ArgumentNullException(nameof(StrongReference), "指针不能为空");
            Pointer = Reference.Pointer;
        }

        //internal PyObject(NewReference Reference)
        //{
        //    Pointer = Reference.Pointer;
        //}

        /// <summary>
        /// 将此引用的所有权转移到 Python C API 函数
        /// </summary>
        /// <returns></returns>
        internal StrongReference Steal()
        {
            GC.SuppressFinalize(this);
            return StrongReference.Take(ref Pointer);
        }

        // ==================================================
        public virtual void Dispose()
        {
            if (IsDisposed || !Runtime.IsInitialized) return;
            GC.SuppressFinalize(this);
            Runtime.Py_DecRef(StrongReference.Take(ref Pointer));
        }

        public override string ToString()
        {
            using (PyEngine.GIL())
            {
                var StrRef = Runtime.PyObject_Str(Ref);
                //PyException.CatchThrowToCLR();
                return Runtime.GetManagedString(StrRef.ToBorrowRef());
            }
        }

        // ==================================================
        #region 元素项访问
        public virtual PyObject GetItem(PyObject Key)
        {
            //using (Key)
            {
                //var Value = HasKey(Key) ? Runtime.PyObject_GetItem(Ref, Key).Obj : None;
                var Value = Runtime.PyObject_GetItem(Ref, Key).Obj;
                //Runtime.PyErr_Clear();

                //Key.Dispose();
                return Value;
            }
        }
        public virtual PyObject GetItem(string Key) => GetItem(new PyString(Key));
        public virtual PyObject GetItem(int Index) => GetItem(new PyInt(Index));


        public virtual bool SetItem(PyObject Key, PyObject Value)
        {
            using (Key)
            return Runtime.PyObject_SetItem(this, Key, Value);
        }
        public virtual bool SetItem(string Key, PyObject Value) => SetItem(new PyString(Key), Value);
        public virtual bool SetItem(int Index, PyObject Value) => SetItem(new PyInt(Index), Value);


        public virtual bool DelItem(PyObject Key)
        {
            using (Key)
            return Runtime.PyObject_DelItem(this, Key);
        }
        public virtual bool DelItem(string Key) => DelItem(new PyString(Key));
        public virtual bool DelItem(int Index) => DelItem(new PyInt(Index));
        /// <summary>
        /// 获取对象长度
        /// </summary>
        /// <returns></returns>
        public virtual nint Length() => Runtime.PyObject_Length(Ref);
        #endregion


        #region 属性访问
        public bool HasAttr(string AttrName, bool Throw = false)
        {
            if (IsNull) throw new NullReferenceException ("对象指针为空");
            var Has = Runtime.PyObject_HasAttrString(this.Ref, AttrName);
            if (!Has && Throw) throw new KeyNotFoundException($"不存在属性 {AttrName}");
            return Has;
        }

        public PyObject GetAttr(string AttrName)
        {
            HasAttr(AttrName, true);
            //if (!HasAttr(AttrName, !true)) return null;
            return Runtime.PyObject_GetAttrString(this, AttrName).Obj;
        }

        public bool SetAttr(string AttrName, PyObject Value)
        {
            //if (!HasAttr(AttrName, true)) return false;
            return Runtime.PyObject_SetAttrString(this, AttrName, Value);
        }

        public bool DelAttr(string AttrName)
        {
            return Runtime.PyObject_DelAttrString(this, AttrName);
        }
        #endregion


        #region 方法对象调用自身
        public PyObject Invoke(PyTuple args, PyDict kwargs = null)
        {
            return Runtime.PyObject_Call(this.Ref, args.Ref, kwargs).Obj;
            //return Runtime.PyObject_CallObject(this.Ref, args.Ref).Obj;
        }
        public PyObject Invoke(PyObject[] args, PyDict kwargs = null)
        {
            return Invoke(new PyTuple(args), kwargs);
        }
        public PyObject Invoke(params PyObject[] args)
        {
            return Invoke(new PyTuple(args), null);
        }
        #endregion


        #region 调用成员方法
        public PyObject InvokeMethod(string MethodName, PyTuple args, PyDict kwargs = null)
        {
            var Method = GetAttr(MethodName);
            var Result = Method.Invoke(args, kwargs);
            return Result;
        }
        public PyObject InvokeMethod(string MethodName, PyTuple args)
        {
            return InvokeMethod(MethodName, args, null);
        }
        public PyObject InvokeMethod(string MethodName, params PyObject[] args)
        {
            return InvokeMethod(MethodName, new PyTuple(args));
        }
        #endregion


        #region 比较
        /// <summary>
        /// 获取 Python 对象的哈希值
        /// </summary>
        /// <returns></returns>
        public override int GetHashCode()
        {
            using var _ = PyEngine.GIL();
            nint pyHash = Runtime.PyObject_Hash(Ref);
            if (pyHash == -1)
            {
                PyEngine.CatchException();
            }
            return pyHash.GetHashCode();
        }

        /// <summary>
        /// 判断指定对象是否等于当前对象
        /// <para>用于 LINQ、集合类、字典 ... 比较</para>
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public override bool Equals(object obj)
        {
            if (obj is null) return false;

            var pyObj = obj as PyObject;
            if (Pointer == pyObj.Pointer) return true;

            int result = Runtime.PyObject_RichCompareBool(this, pyObj, PyCompareOp.EQ);
            if (result < 0) PyEngine.CatchException();
            return result != 0;
        }
        #endregion


        #region 类型
        /// <summary>
        /// 转托管对象
        /// </summary>
        /// <param name="Type"></param>
        /// <returns></returns>
        public object As(Type Type = null)
        {
            if (!PyConverter.ToManagedValue(this, Type ?? PyTypeMap.MapManagedType(this.PyType), out var Result))
            {
                PyEngine.CatchException();
            }
            return Result;
        }
        /// <summary>
        /// 转托管对象
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public T As<T>()
        {
            return (T)As(typeof(T));
        }

        ///// <summary>
        ///// 获取 Python 类型
        ///// </summary>
        ///// <returns></returns>
        //internal PyType GetPyType()
        //{
        //    return new PyType(Runtime.PyObject_Type(Ref).ToBorrowRef());
        //}
        /// <summary>
        /// 获取托管类型
        /// </summary>
        /// <returns></returns>
        internal Type GetManagedType()
        {
            return PyTypeMap.MapManagedType(this.PyType);
        }
        /// <summary>
        /// 判断是否为指定的 Python 类型
        /// </summary>
        /// <param name="Type"></param>
        /// <returns></returns>
        internal bool IsType(PyType Type)
        {
            return Runtime.PyObject_TypeCheck(Ref, Type.Ref);
        }
        /// <summary>
        /// 判断是否为指定的托管类型
        /// </summary>
        /// <param name="managedType"></param>
        /// <returns></returns>
        //public bool IsType(Type managedType)
        //{
        //    if (managedType == typeof(Nullable) && this.IsNull) return true;

        //    var pyType = PyTypeMap.MapPythonType(managedType);
        //    if (pyType != null)
        //    {
        //        return Runtime.PyObject_TypeCheck(Ref, pyType);
        //    }
        //    return false;
        //}
        #endregion

    }

    // 运算符、索引、属性、调用、转换
    public partial class PyObject
    {
        #region 索引访问
        public virtual PyObject this[PyObject Key] { get => GetItem(Key); set => SetItem(Key, value); }
        public virtual PyObject this[string Key] { get => GetItem(Key); set => SetItem(Key, value); }
        public virtual PyObject this[int Index] { get => GetItem(Index); set => SetItem(Index, value); }
        #endregion

        #region 属性访问
        /// <summary>
        /// 访问属性
        /// </summary>
        /// <param name="binder"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public override bool TryGetMember(GetMemberBinder binder, out object result)
        {
            using (PyEngine.GIL())
            {
                result = GetAttr(binder.Name);
            }
            return true;
        }
        /// <summary>
        /// 设置属性
        /// </summary>
        /// <param name="binder"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool TrySetMember(SetMemberBinder binder, object value)
        {
            using (PyEngine.GIL())
            {
                SetAttr(binder.Name, PyConverter.ToPythonValue(value));
            }
            return true;
        }
        #endregion

        #region 运算符
        // PyObject 类型运算符重载
        public static bool operator ==(PyObject a, PyObject b)
        {
            // 如果引用相同（包括都为 null），直接相等
            if (ReferenceEquals(a, b)) return true;
            // 如果有一方是 null，肯定不相等
            if (a is null || b is null) return false;

            // 否则调用 Python 层的比较逻辑
            using var _ = PyEngine.GIL();
            int result = Runtime.PyObject_RichCompareBool(a, b, PyCompareOp.EQ);
            if (result < 0) PyEngine.CatchException();
            return result != 0;
        }

        public static bool operator !=(PyObject a, PyObject b) => !(a == b);

        /// <summary>
        /// 比较
        /// </summary>
        /// <param name="arg"></param>
        /// <param name="op"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private bool PyCompare(PyObject arg, PyCompareOp op, out object result)
        {
            int _result = Runtime.PyObject_RichCompareBool(this, arg.Ref, op);
            result = _result != 0;
            if (_result < 0)
            {
                PyException.Clear();
                return false;
            }
            return true;
        }

        /// <summary>
        /// 二元操作符
        /// </summary>
        /// <param name="binder"></param>
        /// <param name="arg"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public override bool TryBinaryOperation(BinaryOperationBinder binder, object arg, out object? result)
        {
            using var _ = PyEngine.GIL();
            NewReference res;
            if (arg is not PyObject) arg = arg.ToPython();

            switch (binder.Operation)
            {
                case ExpressionType.LessThan:
                    return PyCompare((PyObject)arg, PyCompareOp.LT, out result);
                case ExpressionType.LessThanOrEqual:
                    return PyCompare((PyObject)arg, PyCompareOp.LE, out result);
                case ExpressionType.Equal:
                    return PyCompare((PyObject)arg, PyCompareOp.EQ, out result);
                case ExpressionType.NotEqual:
                    return PyCompare((PyObject)arg, PyCompareOp.NE, out result);
                case ExpressionType.GreaterThan:
                    return PyCompare((PyObject)arg, PyCompareOp.GT, out result);
                case ExpressionType.GreaterThanOrEqual:
                    return PyCompare((PyObject)arg, PyCompareOp.GE, out result);

                case ExpressionType.Add:
                    res = Runtime.PyNumber_Add(this, ((PyObject)arg));
                    break;
                case ExpressionType.AddAssign:
                    res = Runtime.PyNumber_InPlaceAdd(this, ((PyObject)arg));
                    break;
                case ExpressionType.Subtract:
                    res = Runtime.PyNumber_Subtract(this, ((PyObject)arg));
                    break;
                case ExpressionType.SubtractAssign:
                    res = Runtime.PyNumber_InPlaceSubtract(this, ((PyObject)arg));
                    break;
                case ExpressionType.Multiply:
                    res = Runtime.PyNumber_Multiply(this, ((PyObject)arg));
                    break;
                case ExpressionType.MultiplyAssign:
                    res = Runtime.PyNumber_InPlaceMultiply(this, ((PyObject)arg));
                    break;
                case ExpressionType.Divide:
                    res = Runtime.PyNumber_TrueDivide(this, ((PyObject)arg));
                    break;
                case ExpressionType.DivideAssign:
                    res = Runtime.PyNumber_InPlaceTrueDivide(this, ((PyObject)arg));
                    break;
                case ExpressionType.And:
                    res = Runtime.PyNumber_And(this, ((PyObject)arg));
                    break;
                case ExpressionType.AndAssign:
                    res = Runtime.PyNumber_InPlaceAnd(this, ((PyObject)arg));
                    break;
                case ExpressionType.ExclusiveOr:
                    res = Runtime.PyNumber_Xor(this, ((PyObject)arg));
                    break;
                case ExpressionType.ExclusiveOrAssign:
                    res = Runtime.PyNumber_InPlaceXor(this, ((PyObject)arg));
                    break;
                case ExpressionType.LeftShift:
                    res = Runtime.PyNumber_Lshift(this, ((PyObject)arg));
                    break;
                case ExpressionType.LeftShiftAssign:
                    res = Runtime.PyNumber_InPlaceLshift(this, ((PyObject)arg));
                    break;
                case ExpressionType.Modulo:
                    res = Runtime.PyNumber_Remainder(this, ((PyObject)arg));
                    break;
                case ExpressionType.ModuloAssign:
                    res = Runtime.PyNumber_InPlaceRemainder(this, ((PyObject)arg));
                    break;
                case ExpressionType.Or:
                    res = Runtime.PyNumber_Or(this, ((PyObject)arg));
                    break;
                case ExpressionType.OrAssign:
                    res = Runtime.PyNumber_InPlaceOr(this, ((PyObject)arg));
                    break;
                case ExpressionType.Power:
                    res = Runtime.PyNumber_Power(this, ((PyObject)arg));
                    break;
                case ExpressionType.RightShift:
                    res = Runtime.PyNumber_Rshift(this, ((PyObject)arg));
                    break;
                case ExpressionType.RightShiftAssign:
                    res = Runtime.PyNumber_InPlaceRshift(this, ((PyObject)arg));
                    break;
                default:
                    result = null;
                    return false;
            }

            if (res.IsNull) PyEngine.CatchException();

            var obj = res.Obj;
            result = obj;
            if (obj.IsNone) return false;

            return true;
        }

        /// <summary>
        /// 一元操作符
        /// </summary>
        public override bool TryUnaryOperation(UnaryOperationBinder binder, out object? result)
        {
            result = null;

            using var _ = PyEngine.GIL();
            int r;
            NewReference res;

            switch (binder.Operation)
            {
                case ExpressionType.IsTrue: // Python: if obj, Net: if (obj)
                    r = Runtime.PyObject_IsTrue(this);
                    result = r == 1;
                    if (r == -1) Runtime.PyErr_Clear();
                    return r != -1;
                case ExpressionType.IsFalse: // Python: if not obj, Net: if (!obj)
                    r = Runtime.PyObject_IsTrue(this);
                    result = r == 0;
                    if (r == -1) Runtime.PyErr_Clear();
                    return r != -1;
                case ExpressionType.Not: // Python: not obj, Net: !obj
                    r = Runtime.PyObject_Not(this);
                    result = r == 1;
                    if (r == -1) Runtime.PyErr_Clear();
                    return r != -1;

                case ExpressionType.Negate: // -x
                    res = Runtime.PyNumber_Negative(this);
                    break;
                case ExpressionType.UnaryPlus: // +x
                    res = Runtime.PyNumber_Positive(this);
                    break;
                case ExpressionType.OnesComplement: // ~x
                    res = Runtime.PyNumber_Invert(this);
                    break;
                case ExpressionType.Increment:
                    res = Runtime.PyNumber_Add(this, new PyInt(1));
                    break;
                case ExpressionType.Decrement:
                    res = Runtime.PyNumber_Subtract(this, new PyInt(1));
                    break;
                default:
                    result = null;
                    return false;
            }

            result = new PyObject(res.Steal());
            return true;
        }
        #endregion

        #region 方法、类型
        /// <summary>
        /// 调用成员方法
        /// </summary>
        /// <param name="binder"></param>
        /// <param name="args"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public override bool TryInvokeMember(InvokeMemberBinder binder, object[] args, out object result)
        {
            using (PyEngine.GIL())
            {
                result = null;
                PyTuple PyArgs = null;
                PyKeywordArgs KwArgs = null;

                // 调用 builtins.print("123", 666, sep: "|")
                // args = "123", 666, "|"
                // 参数数量 3
                // 关键字参数数量 1
                // 常规参数数量 3 - 1 = 2
                // 关键字参数名称和值 ["sep"] "|"

                if (this.HasAttr(binder.Name) && Runtime.PyCallable_Check(this.GetAttr(binder.Name)))
                {
                    try
                    {
                        var CallInfo = binder.CallInfo;
                        var NameArgNum = CallInfo.ArgumentNames.Count;
                        var NormalArgNum = CallInfo.ArgumentCount - NameArgNum;
                        PyArgs = new PyTuple(NormalArgNum);

                        //System.IO.File.AppendAllText(@"C:\c4d_test.txt", $"{this} | {binder.Name} | {args}\n");
                        //if (binder.Name == "GetFrame")
                        //{
                        //    Console.WriteLine();
                        //}

                        for (int i = 0; i < NormalArgNum; i++)
                        {
                            //if (this.ToString().Contains("新场次02/场次") && binder.Name == "GetCamera")
                            //{
                            //    Console.WriteLine();
                            //}

                            var Value = args[i];
                            PyArgs[i] = PyConverter.ToPythonValue(Value);
                            //System.IO.File.AppendAllText(@"C:\c4d_test.txt", $"{this} | {binder.Name} | {Value}\n");
                        }

                        if (NameArgNum > 0)
                        {
                            KwArgs = new PyKeywordArgs();
                            for (int i = 0; i < NameArgNum; i++)
                            {
                                var Key = CallInfo.ArgumentNames[i];
                                var Value = args[NormalArgNum + i];
                                KwArgs[Key] = PyConverter.ToPythonValue(Value);
                            }
                        }

                        result = InvokeMethod(binder.Name, PyArgs, KwArgs);
                    }
                    finally
                    {
                        //PyArgs?.Dispose(); // 释放会导致崩溃？
                        //KwArgs?.Dispose();
                    }

                    //PyEngine.CatchException();
                }
                else
                {
                    return base.TryInvokeMember(binder, args, out result);
                }

                return true;
            }
        }
        /// <summary>
        /// 类型转换
        /// </summary>
        /// <param name="binder"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public override bool TryConvert(ConvertBinder binder, out object result)
        {
            result = PyConverter.ToManagedValue(this, binder.Type, out object ManagedResult) ? ManagedResult : null;

            //// dynamic d = new MyDynamic();
            //// 显式转换 int val = (int)d;
            //if (binder.Explicit)
            //{

            //}
            //else
            //{
            //    // 隐式转换 string s = d;
            //}

            //PyEngine.CatchException();
            return true;
        }

        #endregion

    }
    

    /// <summary>
    /// Python 对象扩展方法
    /// </summary>
    public static class PyObjectExtensions
    {
        public static PyDict AsPyDict(this PyObject obj) => new PyDict(obj);

        public static PyFloat AsPyFloat(this PyObject obj) => new PyFloat(obj);
        public static PyInt AsPyInt(this PyObject obj) => new PyInt(obj);

        public static PyList AsPyList(this PyObject obj) => new PyList(obj);
        public static PyTuple AsPyTuple(this PyObject obj) => new PyTuple(obj);

        public static PyModule AsPyModule(this PyObject obj) => new PyModule(obj);
        public static PyString AsPyString(this PyObject obj) => new PyString(obj);

    }

}
