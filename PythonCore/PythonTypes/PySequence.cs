using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 序列
    /// <para>https://docs.python.org/zh-cn/3.13/glossary.html#term-sequence</para>
    /// </summary>
    public class PySequence : PyIterable
    {
        internal PySequence(BorrowedReference Reference) : base(Reference) { }
        internal PySequence(in StrongReference Reference) : base(Reference) { }

        public PySequence() : base() { }

        /// <summary>
        /// 判断序列是否包含指定项
        /// </summary>
        /// <param name="item"></param>
        /// <returns></returns>
        public bool Contains(PyObject item)
        {
            return Runtime.PySequence_Contains(this, item);
        }
        /// <summary>
        /// 获取序列中指定项的索引
        /// </summary>
        /// <param name="item"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public nint Index(PyObject item)
        {
            if (item is null) throw new ArgumentNullException(nameof(item));

            nint index = Runtime.PySequence_Index(this, item);
            if (index < 0)
            {
                Runtime.PyErr_Clear();
                return -1;
            }
            return index;
        }
    }

    public static class PySequenceExtensions
    {
        public static bool Contains(this PySequence obj, object item)
        {
            return obj.Contains(item.ToPython());
        }

        public static nint Index(this PySequence obj, object item)
        {
            return obj.Index(item.ToPython());
        }
    }
}
