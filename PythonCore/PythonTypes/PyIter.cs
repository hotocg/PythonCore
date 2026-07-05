using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 迭代器
    /// <para>https://docs.python.org/zh-cn/3.13/glossary.html#term-iterator</para>
    /// <para>https://docs.python.org/zh-cn/3/c-api/iterator.html</para>
    /// </summary>
    public class PyIter : PyObject, IEnumerator<PyObject>
    {
        private PyObject _Current;
        // ==========
        internal PyIter(BorrowedReference Reference) : base(Reference) { }
        internal PyIter(in StrongReference Reference) : base(Reference) { }
        internal PyIter() : base() { }

        public PyIter(PyObject obj) : base(obj.IsNull ? BorrowedReference.Null : obj.Ref)
        {

        }

        public static PyIter GetIter(PyObject obj)
        {
            return new PyIter(Runtime.PyObject_GetIter(obj).ToStrongRef());
        }

        public override void Dispose()
        {
            _Current = null;
            base.Dispose();
        }

        // ==========
        public PyObject Current => _Current ?? throw new NotImplementedException();
        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            var Next = Runtime.PyIter_Next(this);
            if (Next.IsNull)
            {
                PyEngine.CatchException();

                _Current = null;
                return false;
            }

            _Current = Next.Obj;
            return true;
        }

        public void Reset()
        {
            throw new NotImplementedException();
        }
    }

}
