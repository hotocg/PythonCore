using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PythonCore
{
    public class PyList : PySequence
    {
        internal PyList(BorrowedReference Reference) : base(Reference) { }
        internal PyList(in StrongReference Reference) : base(Reference) { }

        public PyList() : base(Runtime.PyList_New(0).ToBorrowRef()) { }

        public PyList(PyObject obj) : base(obj.IsNull ? BorrowedReference.Null : obj.Ref)
        {

        }

        public PyList(PyObject[] objs)
        {
            var List = Runtime.PyList_New(objs.Length).ToBorrowRef();
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] != null)
                {
                    Runtime.PyList_SetItem(List, i, objs[i].Ref);
                }
            }
            this.Pointer = List.Pointer;
        }
        public PyList(params object[] objs) : this(objs.Select(x => x.ToPython()).ToArray()) { }

        public void Append(PyObject Value)
        {
            Runtime.PyList_Append(this, Value);
        }

        public void Insert(int index, PyObject Value)
        {
            Runtime.PyList_Insert(this, index, Value);
        }

        public void Reverse()
        {
            Runtime.PyList_Reverse(this);
        }

        public void Sort()
        {
            Runtime.PyList_Sort(this);
        }

    }
}
