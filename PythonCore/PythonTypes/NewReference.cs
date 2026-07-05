using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 新的引用
    /// </summary>
    ref struct NewReference
    {
        public IntPtr Pointer = IntPtr.Zero;
        public bool IsNull => Pointer == IntPtr.Zero;

        public NewReference(BorrowedReference Reference)
        {
            Pointer = Reference.Pointer;
            PyException.CatchThrowToCLR();
        }

        public NewReference(NewReference Reference)
        {
            Pointer = Reference.Pointer;
            PyException.CatchThrowToCLR();
        }

        public PyObject Obj => new PyObject(ToBorrowRef());
        //public PyType ToPyType() => new PyType(ToBorrowRef());
        public BorrowedReference ToBorrowRef() => new BorrowedReference(Pointer);
        public StrongReference ToStrongRef() => new StrongReference(Pointer);

        /// <summary>
        /// 将此引用的所有权转移到 Python C API 函数
        /// </summary>
        /// <returns></returns>
        //public StrongReference Steal() => StrongReference.Take(ref Pointer);
        public StrongReference Steal()
        {
            var ptr = Pointer;
            Pointer = IntPtr.Zero;
            return new StrongReference(ptr);
        }

        public void Dispose()
        {
            if (IsNull || !Runtime.IsInitialized) return;
            Runtime.Py_DecRef(Steal());
        }


        public static bool operator ==(NewReference _ref, NullOperator? _null) => _ref.IsNull;
        public static bool operator !=(NewReference _ref, NullOperator? _null) => !_ref.IsNull;


    }
}
