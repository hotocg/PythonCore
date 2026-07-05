using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PythonCore
{
    /// <summary>
    /// Python 引擎
    /// </summary>
    public class PyEngine
    {
        /// <summary>
        /// Python DLL 路径
        /// </summary>
        public static string PythonDll
        {
            get => Runtime._PythonDll;
            set
            {
                if (Runtime.IsInitialized) throw new InvalidOperationException("该属性只能在 PythonEngine 初始化之前设置");
                Runtime._PythonDll = value;
                if (PythonVersion.Major < 3) PythonSysPath = Path.Combine(Path.GetDirectoryName(value), "lib"); // 低版本 ImportError: No module named site
            }
        }

        /// <summary>
        /// Python 根目录
        /// </summary>
        public static string PythonHome
        {
            get => StrPtr.PtrToString(Runtime.Py_GetPythonHome(), true);
            set
            {
                Runtime.Py_SetPythonHome(value);
            }
        }

        /// <summary>
        /// 设置 Python 模块搜索路径
        /// </summary>
        public static string PythonSysPath
        {
            get => StrPtr.PtrToString(Runtime.Py_GetPath(), true);
            set
            {
                //Environment.SetEnvironmentVariable("PYTHONIOENCODING", "UTF-8");
                Environment.SetEnvironmentVariable("PYTHONPATH", value);

                if (Runtime.Delegates.Py_SetPath != null)
                {
                    Environment.SetEnvironmentVariable("PYTHONPATH", null);
                    Runtime.Py_SetPath(value);
                }
                else
                {
                    //if (!IsInitialized) throw new Exception("Python 未初始化");
                    //Runtime.PySys_SetPath(value);
                }
            }
        }

        /// <summary>
        /// Python 版本
        /// </summary>
        public static Version PythonVersion => Runtime._PythonVersion;

        /// <summary>
        /// 是否已初始化
        /// </summary>
        public static bool IsInitialized { get { return Runtime.IsInitialized; } }

        /// <summary>
        /// 显示配置信息
        /// </summary>
        public static void ShowConfigInfo()
        {
            Exec(@"
                import sys, sysconfig, os

                print('Python path configuration:')
                print(""  PYTHONHOME = %s"" % os.environ.get('PYTHONHOME'))
                print(""  PYTHONPATH = %s"" % os.environ.get('PYTHONPATH'))

                print(""  sys.base_prefix = %s"" % getattr(sys, 'base_prefix', ''))
                print(""  sys.base_exec_prefix = %s"" % getattr(sys, 'base_exec_prefix', ''))

                print(""  sys.executable = %s"" % sys.executable)
                print(""  sys.prefix = %s"" % sys.prefix)
                print(""  sys.exec_prefix = %s"" % sys.exec_prefix)

                print('  sys.path = [')
                for p in sys.path:
                    print('    ' + p)
                print('  ]')
            ");
        }

        // ==================================================
        /// <summary>
        /// 初始化
        /// </summary>
        public static void Initialize()
        {
            Runtime.Initialize(InitSigs: false);
        }

        public static void Initialize(string PythonDllPath)
        {
            if (!File.Exists(PythonDllPath)) PythonDllPath = Runtime.GetDefaultPythonDll();
            if (!Runtime.IsInitialized) PythonDll = PythonDllPath;
            Runtime.Initialize(InitSigs: false);
        }

        /// <summary>
        /// 关闭
        /// </summary>
        public static void Shutdown()
        {
            Runtime.Shutdown();
        }

        /// <summary>
        /// 获取全局解释器锁
        /// <para>-------------------------</para>
        /// <para>Python 解释器不是完全线程安全的，多线程需要使用 GIL</para>
        /// <para>只有获得 GIL 的线程才能在 Python 对象上执行操作或调用 Python/C API 函数</para>
        /// </summary>
        /// <returns></returns>
        public static GILState GIL() => new GILState();

        /// <summary>
        /// 线程安全执行
        /// </summary>
        public static T GILFunc<T>(Func<T> func)
        {
            using (new GILState())
            {
                return func();
            }
        }

        /// <summary>
        /// 在当前线程获取全局解释器锁
        /// </summary>
        /// <returns></returns>
        public static ThreadState ThreadGIL() => new ThreadState();

        /// <summary>
        /// 捕获 Python 异常，如果有则抛出到 CLR 异常
        /// </summary>
        public static void CatchException()
        {
            using (GIL())
            {
                PyException.CatchThrowToCLR();
            }
        }

        /// <summary>
        /// 打印
        /// </summary>
        /// <param name="values"></param>
        public static void PyPrint(params object[] values)
        {
            Runtime.PySys_WriteStdout(string.Join(" ", values.Select(v => v?.ToString() ?? "None")));

            //dynamic builtins = PyModule.Import(Runtime._PythonVersion.Major >= 3 ? "builtins" : "__builtin__");
            //builtins.print(message);
        }

        // ==================================================
        /// <summary>
        /// 全局变量
        /// </summary>
        public static PyDict Globals;
        //public static PyDict Locals;

        /// <summary>
        /// 执行 Python 代码并返回结果
        /// <para> -------------------- -------------------- </para>
        /// <para>单行语句: 1+2</para>
        /// <para> -------------------- -------------------- </para>
        /// <para>多行语句使用 return :</para>
        /// <para>A = 1</para>
        /// <para>B = 2</para>
        /// <para>return A + B</para>
        /// <para> -------------------- -------------------- </para>
        /// </summary>
        /// <param name="Code"></param>
        /// <param name="ReturnResult"></param>
        /// <param name="HostedInPython"></param>
        /// <returns>3</returns>
        //public static PyObject Exec(string Code, bool UsedFunc = true, bool HostedInPython = true)
        public static PyObject Exec(string Code, bool ReturnResult = true)
        {
            //if (!HostedInPython) Initialize();
            if (!IsInitialized) Initialize();
            PyObject PyObj = null;
            if (string.IsNullOrEmpty(Code)) return PyObj;

            //C4DTest(); return null;

            using (GIL())
            {
                if (ReturnResult)
                {
                    var Lines = Code.Split(new string[] { "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                    // 单行语句
                    if (Lines.Length == 1)
                    {
                        if (!Code.Contains(";") && !Code.StartsWith("return")) Code = $@"return {Code}"; // 确保有 return
                        if (!Code.StartsWith("\t")) Code = "\t" + Code; // 确保缩进正确
                    }

                    var FullCommand = new StringBuilder();
                    FullCommand.AppendLine("def y_TempFn():");
                    FullCommand.AppendLine(Code);
                    FullCommand.AppendLine("y_TempFn_Result = y_TempFn()");
                    //FullCommand.AppendLine("try:");
                    //FullCommand.AppendLine("\t" + "y_TempFn_Result = y_TempFn()");
                    //FullCommand.AppendLine("except Exception as ex:");
                    //FullCommand.AppendLine("\t" + "y_TempFn_Result = ex");

                    Code = FullCommand.ToString();
                }

                //Console.WriteLine(Code);
                Code = Code.Replace("\r", string.Empty); // 低版本需要去掉回车符


                //Runtime.PyRun_SimpleStringFlags(Bytes, Flags);


                // 定义一个全局变量
                if (Globals == null)
                {
                    var CurFrameGlobals = Runtime.PyEval_GetGlobals();
                    Globals = CurFrameGlobals.IsNull ? new PyDict() : new PyDict(CurFrameGlobals);
                }
                var Locals = Globals;

                // 执行
                var Result = Runtime.PyRun_StringFlags(new StrPtr(Code), RunStartType.Py_file_input, Globals, Locals);
                //Console.WriteLine(Result.ToPyObj());

                //Runtime.PyRun_StringFlags(new StrPtr(@"aaa = 1+1"), RunStartType.Py_file_input, Globals, Locals, Flags);
                //Runtime.PyRun_StringFlags(new StrPtr(@"y_TempFn_Result = aaa"), RunStartType.Py_file_input, Globals, Locals, Flags);



                //Console.WriteLine(Globals.GetType());
                //Console.WriteLine(Globals.ToString());
                //Console.WriteLine(Locals.ToString());
                CatchException();

                // 从字典获取值
                if (ReturnResult)
                {
                    //var ValueRef = Runtime.PyDict_GetItemString(Globals, "y_TempFn_Result");
                    //PyObj = ValueRef.Obj;
                    PyObj = Globals.GetItem("y_TempFn_Result");
                    //PyObj = Globals;
                }

                //ThrowException("666");

            }

            //if (!HostedInPython) Shutdown();

            return PyObj;
        }


    }
}
