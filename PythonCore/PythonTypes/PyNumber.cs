using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    public class PyNumber : PyObject
    {
        internal PyNumber(BorrowedReference Reference) : base(Reference) { }
        internal PyNumber(in StrongReference Reference) : base(Reference) { }




    }
}
