using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PythonCore
{
    public class PyTuple : PySequence
    {
        internal PyTuple(BorrowedReference Reference) : base(Reference) { }
        internal PyTuple(in StrongReference Reference) : base(Reference) { }

        public PyTuple(int Size = 0) : base(Runtime.PyTuple_New(Size).Steal()) { }

        public PyTuple(PyObject obj) : base(obj.IsNull ? BorrowedReference.Null : obj.Ref)
        {

        }

        public override bool SetItem(int Index, PyObject Value)
        {
            return Runtime.PyTuple_SetItem(this, Index, Value);
        }

        #region 索引属性
        public override PyObject this[int Index] { get => GetItem(Index); set => SetItem(Index, value); }
        #endregion

        public PyTuple(PyObject[] objs)
        {
            var List = Runtime.PyTuple_New(objs.Length).ToBorrowRef();
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] != null)
                {
                    Runtime.PyTuple_SetItem(List, i, objs[i]);
                }
            }
            this.Pointer = List.Pointer;
        }
        public PyTuple(params object[] objs) : this(objs.Select(x => x.ToPython()).ToArray()) { }



    }
}
