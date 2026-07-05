using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 对象引用
    /// <para>https://docs.python.org/zh-cn/3.13/glossary.html#term-borrowed-reference</para>
    /// </summary>
    readonly ref struct BorrowedReference
    {
        public readonly IntPtr Pointer = IntPtr.Zero;
        public bool IsNull => this.Pointer == IntPtr.Zero;

        public static BorrowedReference Null => new();
        public PyObject Obj => new PyObject(this);

        public BorrowedReference(IntPtr Pointer)
        {
            this.Pointer = Pointer;
            PyException.CatchThrowToCLR();
        }

        public override int GetHashCode() => Pointer.GetHashCode();
        public override bool Equals(object obj)
        {
            if (obj is IntPtr ptr) return ptr == Pointer;
            return false;
        }


        public static bool operator ==(BorrowedReference a, BorrowedReference b) => a.Pointer == b.Pointer;
        public static bool operator !=(BorrowedReference a, BorrowedReference b) => a.Pointer != b.Pointer;

        public static bool operator ==(BorrowedReference _ref, NullOperator? _null) => _ref.IsNull;
        public static bool operator !=(BorrowedReference _ref, NullOperator? _null) => !_ref.IsNull;
        public static bool operator ==(NullOperator? _null, BorrowedReference _ref) => _ref.IsNull;
        public static bool operator !=(NullOperator? _null, BorrowedReference _ref) => !_ref.IsNull;


        public static implicit operator BorrowedReference(PyObject PyObj) => PyObj == null ? Null : PyObj.Ref; // 隐式转换 (BorrowedReference br = somePyObject)

    }
}
