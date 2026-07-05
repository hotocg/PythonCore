using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// Python 异常
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/exceptions.html#standard-exceptions</para>
    /// </summary>
    internal class PyException
    {
        internal static PyObject Exception;
        internal static PyObject RuntimeError;
        internal static PyObject ScriptError;

        internal static PyObject WarningsModule;

        internal static void Initialize()
        {
            var Builtins = Runtime.PyEval_GetBuiltins();

            Exception = Runtime.PyDict_GetItemString(Builtins, nameof(Exception)).Obj;
            RuntimeError = Runtime.PyDict_GetItemString(Builtins, nameof(RuntimeError)).Obj;

            ScriptError = Runtime.PyErr_NewException(new StrPtr("Core.ScriptError"), BorrowedReference.Null, BorrowedReference.Null).Obj;

            //WarningsModule = PyModule.Import("warnings");


        }

        /// <summary>
        /// 清空 Python 异常
        /// </summary>
        public static void Clear()
        {
            Runtime.PyErr_Clear();
        }

        /// <summary>
        /// 抛出 Python 异常
        /// </summary>
        /// <param name="Message"></param>
        public static void Throw(string Message)
        {
            Runtime.PyErr_SetString(Exception, new StrPtr(Message));
        }

        /// <summary>
        /// 捕获 Python 异常，如果有则抛出到 CLR 异常
        /// </summary>
        public static void CatchThrowToCLR()
        {
            //using (PyEngine.GIL())
            {
                var ExceptionRef = Runtime.PyErr_Occurred();
                if (!ExceptionRef.IsNull)
                {
                    NewReference type, value, traceback;
                    Runtime.PyErr_Fetch(out type, out value, out traceback);
                    Runtime.PyErr_NormalizeException(ref type, ref value, ref traceback);

                    var Info = new StringBuilder();
                    Info.AppendLine();
                    Info.AppendLine(new string('-', 50));

                    using var m_traceback = PyModule.Import("traceback");
                    using var infoList = !traceback.Obj.IsNull
                        ? m_traceback.InvokeMethod("format_exception", type.Obj, value.Obj, traceback.Obj)
                        : m_traceback.InvokeMethod("format_exception_only", type.Obj, value.Obj);

                    //Info.AppendLine($"{string.Join("\n", infoList.As<string[]>().Select(x => x.Trim('\n')))}");
                    Info.Append($"{string.Join("", infoList.As<string[]>())}");

                    //if (!string.IsNullOrEmpty(OtherMessage)) Info.AppendLine(OtherMessage);
                    Info.Append(new string('-', 50));

                    throw new Exception(Info.ToString());
                }
            }
        }

    }
}
