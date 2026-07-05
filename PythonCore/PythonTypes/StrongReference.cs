using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 强引用
    /// <para>https://docs.python.org/zh-cn/3.13/glossary.html#term-strong-reference</para>
    /// </summary>
    readonly ref struct StrongReference
    {
        public readonly IntPtr Pointer = IntPtr.Zero;
        public bool IsNull => Pointer == IntPtr.Zero;

        public StrongReference(IntPtr Pointer)
        {
            this.Pointer = Pointer;
            PyException.CatchThrowToCLR();
        }

        /// <summary>
        /// 将此引用的所有权转移到 Python C API 函数
        /// </summary>
        /// <returns></returns>
        public static StrongReference Take(ref IntPtr Ptr)
        {
            var RefPtr = Ptr;
            Ptr = IntPtr.Zero;
            return new StrongReference(RefPtr);
        }


        public static bool operator ==(StrongReference _ref, NullOperator? _null) => _ref.IsNull;
        public static bool operator !=(StrongReference _ref, NullOperator? _null) => !_ref.IsNull;


        public static implicit operator StrongReference(PyObject PyObj) => PyObj == null ? new StrongReference() : new StrongReference(PyObj.Pointer); // 隐式转换

    }

}
