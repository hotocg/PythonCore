using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    public class PyInt : PyNumber
    {
        internal PyInt(BorrowedReference Reference) : base(Reference) { }
        internal PyInt(in StrongReference Reference) : base(Reference) { }


        public PyInt(PyObject value) : base(value.Ref)
        {
        }
        public PyInt(int value) : base(Runtime.PyLong_FromLongLong(value).ToBorrowRef())
        {
        }
        public PyInt(long value) : base(Runtime.PyLong_FromLongLong(value).ToBorrowRef())
        {
        }
        public PyInt(ulong value) : base(Runtime.PyLong_FromUnsignedLongLong(value).ToBorrowRef())
        {
        }
        public PyInt(string value) : base(Runtime.PyLong_FromString(new StrPtr(value), IntPtr.Zero, 0).ToBorrowRef())
        {
        }

    }
}
