using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 多个合作线程的共享状态
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/init.html#c.PyInterpreterState</para>
    /// </summary>
    internal struct PyInterpreterState
    {
        public IntPtr Pointer;
    }

    /// <summary>
    /// 单个线程状态
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/init.html#c.PyThreadState</para>
    /// </summary>
    internal struct PyThreadState
    {
        PyInterpreterState interp;
    }

    /// <summary>
    /// 线程状态
    /// </summary>
    public class ThreadState : IDisposable
    {
        private PyThreadState State;
        private bool IsDisposed = false;

        internal ThreadState()
        {
            State = Runtime.PyEval_SaveThread();
        }

        /// <summary>
        /// 必须手动释放
        /// </summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            Runtime.PyEval_RestoreThread(State);
            GC.SuppressFinalize(this); // 防止析构函数再被调用
            IsDisposed = true;
        }

        ~ThreadState()
        {
            // 提醒必须释放
            if (Runtime.IsInitialized) throw new InvalidOperationException("Thread GIL 未被正确释放");
        }

    }


}
