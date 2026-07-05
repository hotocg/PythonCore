using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    public class PyString : PySequence, IComparable<PyString>, IEquatable<PyString>
    {
        internal PyString(BorrowedReference Reference) : base(Reference) { }
        internal PyString(in StrongReference Reference) : base(Reference) { }

        public PyString() : this("") { }

        public PyString(string str)
        {
            var Str = new StrPtr(str);
            var NewRef = Runtime._PythonVersion.Major >= 3 ? Runtime.PyUnicode_FromString(Str) : Runtime.PyString_FromString(Str);
            this.Pointer = NewRef.Pointer;
        }


        public int CompareTo(PyString other) => string.Compare(this.ToString(), other.ToString(), StringComparison.CurrentCulture);
        public bool Equals(PyString other) => this.ToString().Equals(other.ToString(), StringComparison.CurrentCulture);
        public int CompareTo(string other) => string.Compare(this.ToString(), other, StringComparison.CurrentCulture);
        public bool Equals(string other) => this.ToString().Equals(other, StringComparison.CurrentCulture);


    }
}
