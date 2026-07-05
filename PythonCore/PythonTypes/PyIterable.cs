using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 可迭代对象
    /// <para>https://docs.python.org/zh-cn/3.13/glossary.html#term-iterable</para>
    /// </summary>
    public class PyIterable : PyObject, IEnumerable<PyObject>
    {
        private PyObject Current;
        internal PyIterable(BorrowedReference Reference) : base(Reference) { }
        internal PyIterable(in StrongReference Reference) : base(Reference) { }

        internal PyIterable() : base() { }

        public PyIterable(PyObject obj) : base(obj.IsNull ? BorrowedReference.Null : obj.Ref)
        {

        }

        public PyIter GetEnumerator()
        {
            return PyIter.GetIter(this);
        }

        IEnumerator<PyObject> IEnumerable<PyObject>.GetEnumerator() => GetEnumerator(); // 泛型接口支持 foreach、LINQ
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); // 非泛型接口支持非泛型 foreach

    }

}
