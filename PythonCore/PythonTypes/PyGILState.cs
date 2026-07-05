using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// GIL 状态
    /// </summary>
    internal enum PyGILState_STATE
    {
        /// <summary>
        /// 已持有锁
        /// </summary>
        PyGILState_LOCKED,
        /// <summary>
        /// 未持有锁
        /// </summary>
        PyGILState_UNLOCKED
    }

    /// <summary>
    /// Python GIL (Global Interpreter Lock) 全局解释器锁
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/init.html#thread-state-and-the-global-interpreter-lock</para>
    /// </summary>
    public class GILState : IDisposable
    {
        private PyGILState_STATE State;
        private bool IsDisposed = false;

        private bool IsCatchThrow = true;

        internal GILState(bool IsCatchThrow = true)
        {
            //if (!PyEngine.IsInitialized) PyEngine.Initialize();
            State = Runtime.PyGILState_Ensure();
            this.IsCatchThrow = IsCatchThrow;
        }

        /// <summary>
        /// 必须手动释放
        /// </summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            Runtime.PyGILState_Release(State);
            GC.SuppressFinalize(this); // 防止析构函数再被调用
            IsDisposed = true;

            //if (IsCatchThrow) PyException.CatchThrowToCLR();
        }

        ~GILState()
        {
            // 提醒必须释放
            if (PyEngine.IsInitialized) throw new InvalidOperationException("GIL 未被正确释放");
        }

    }

}
