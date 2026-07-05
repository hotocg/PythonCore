using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    public class PyFloat : PyNumber
    {
        internal PyFloat(BorrowedReference Reference) : base(Reference) { }
        internal PyFloat(in StrongReference Reference) : base(Reference) { }

        public PyFloat(PyObject value) : base(value.Ref)
        {
        }
        public PyFloat(double value) : base(Runtime.PyFloat_FromDouble(value).ToBorrowRef())
        {
        }
        public PyFloat(string value) : base(Runtime.PyFloat_FromString(new PyString(value)).ToBorrowRef())
        {
        }

        public double ToDouble => Runtime.PyFloat_AsDouble(Ref);


    }
}
