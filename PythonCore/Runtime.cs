using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using static PythonCore.Runtime.Delegates;

namespace PythonCore
{
    public unsafe partial class Runtime
    {
        /// <summary>
        /// Python DLL 路径
        /// </summary>
        internal static string _PythonDll = GetDefaultPythonDll();

        /// <summary>
        /// Python 版本
        /// </summary>
        internal static Version _PythonVersion
        {
            get
            {
                var VerInfo = FileVersionInfo.GetVersionInfo(_PythonDll);
                return new Version(VerInfo.ProductMajorPart, VerInfo.ProductMinorPart, VerInfo.ProductBuildPart, VerInfo.ProductPrivatePart);
            }
        }

        /// <summary>
        /// 获取默认的 Python DLL 路径
        /// </summary>
        /// <returns></returns>
        public static string GetDefaultPythonDll()
        {
            var DllPath = "";

            try
            {
                //var LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                //var PythonRootDir = Path.Combine(LocalAppData, @"Programs\Python");
                //if (Directory.Exists(PythonRootDir))
                //{
                //    var PythonHome = Directory.GetDirectories(PythonRootDir, $"Python*").FirstOrDefault();
                //    if (!string.IsNullOrEmpty(PythonHome))
                //    {
                //        DllPath = Directory.GetFiles(PythonHome, "python*.dll").LastOrDefault();
                //    }
                //}

                var p = new Process();
                p.StartInfo = new ProcessStartInfo
                {
                    FileName = "python.exe",
                    Arguments = $"-c \"import sys,os;" +
                    $"DllName = 'python{{}}{{}}.dll'.format(sys.version_info.major, sys.version_info.minor);" +
                    $"print(os.path.join(os.path.dirname(sys.executable), DllName))\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                p.Start();
                DllPath = p.StandardOutput.ReadToEnd();
                p.WaitForExit();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Python Dll Not Found: {ex}");
            }

            return DllPath.Trim();
        }

        /// <summary>
        /// 是否已初始化
        /// </summary>
        internal static bool IsInitialized = false;

        internal static void Initialize(bool InitSigs = false)
        {
            if (IsInitialized) return;
            IsInitialized = true;
            //InitAPI();

            //var SysPath = @"C:\Users\Administrator\AppData\Local\Programs\Python\Python312\python312.zip;C:\Users\Administrator\AppData\Local\Programs\Python\Python312\DLLs;C:\Users\Administrator\AppData\Local\Programs\Python\Python312\Lib;E:\MyCode\Cinema4D Script\Develop\MasterYi.C4D\Test\bin\Debug";
            //PythonEngine.PythonSysPath = SysPath;
            //Console.WriteLine($"{PythonEngine.PythonSysPath}");

            if (!Py_IsInitialized())
            {
                Py_InitializeEx(InitSigs);

                //if (PyEval_ThreadsInitialized() == 0)
                //{
                //    PyEval_InitThreads();
                //}

            }

            using (PyEngine.GIL())
            {
                PyException.Initialize();
                PyTypeMap.Initialize();

                //var MainModule = PyImport_AddModule("__main__");
                //var Globals = PyModule_GetDict(MainModule);
                //var Module = PyImport_AddModule("MasterYi");

                //Runtime.PyModule_AddObject(module, "MyError", ExceptionTest);
                //var Module = Runtime.PyImport_AddModule("__main__");
                //var Module = Runtime.PyModule_New("__main__");
                //Runtime.PyModule_AddObject(Module.ToBorrowRef(), "ExceptionTest", ExceptionTest.ToBorrowRef());


            }

            //PyEngine.CatchException();
        }

        internal static void Shutdown()
        {
            if (!Py_IsInitialized() || !IsInitialized) return;
            Py_Finalize();

            //GC.Collect();
            //GC.WaitForPendingFinalizers();

            IsInitialized = false;
        }

        // ==================================================
        /// <summary>
        /// 获取托管字符串
        /// </summary>
        /// <param name="op">PyString、PyUnicode</param>
        /// <returns></returns>
        internal static string GetManagedString(in BorrowedReference op)
        {
            var Str = _PythonVersion.Major >= 3 ? PyUnicode_AsUTF8(op) : PyString_AsString(op);
            return StrPtr.PtrToString(Str);
        }

        // ==================================================
        /// <summary>
        /// 初始化 Python 解释器
        /// <para>https://docs.python.org/zh-cn/3.13/c-api/init.html#initializing-and-finalizing-the-interpreter</para>
        /// </summary>
        /// <param name="initsigs"></param>
        internal static void Py_InitializeEx(bool initsigs) => Delegates.Py_InitializeEx(initsigs ? 1 : 0);
        /// <summary>
        /// 检查 Python 是否已初始化
        /// </summary>
        internal static bool Py_IsInitialized() => Delegates.Py_IsInitialized() != 0;
        /// <summary>
        /// 销毁 Python 解释器
        /// </summary>
        internal static void Py_Finalize() => Delegates.Py_Finalize();

        /// <summary>
        /// 持有对象引用
        /// </summary>
        /// <param name="ob"></param>
        internal static void Py_IncRef(BorrowedReference ob) => Delegates.Py_IncRef(ob);

        /// <summary>
        /// 释放对象引用
        /// </summary>
        /// <param name="op"></param>
        internal static void Py_DecRef(StrongReference op)
        {
            if (!op.IsNull)
            {
                Delegates.Py_DecRef(op);
            }
        }


        // ==========
        internal static void SetNoSiteFlag()
        {
            Delegates.Py_NoSiteFlag = 1;
        }

        /// <summary>
        /// 获取 Python 根目录
        /// </summary>
        /// <returns></returns>
        internal static IntPtr Py_GetPythonHome() => Delegates.Py_GetPythonHome();
        /// <summary>
        /// 设置 Python 根目录
        /// </summary>
        /// <param name="path"></param>
        internal static void Py_SetPythonHome(string path) => Delegates.Py_SetPythonHome(path);
        /// <summary>
        /// 获取 Python 模块搜索路径
        /// <para>https://docs.python.org/zh-cn/3.11/c-api/init.html#c.Py_GetPath</para>
        /// </summary>
        /// <returns>wchar_t*</returns>
        internal static IntPtr Py_GetPath() => Delegates.Py_GetPath();
        /// <summary>
        /// 初始化之前，设置 Python 模块搜索路径
        /// </summary>
        /// <param name="path"></param>
        internal static void Py_SetPath(string path) => Delegates.Py_SetPath(path);
        /// <summary>
        /// 运行时，设置 Python 模块搜索路径（sys.path）
        /// <para>https://docs.python.org/zh-cn/3.13/using/cmdline.html#environment-variables</para>
        /// </summary>
        /// <param name="path"></param>
        internal static void PySys_SetPath(string path) => Delegates.PySys_SetPath(path);



        // ==========
        /// <summary>
        /// 获取全局解释器锁
        /// </summary>
        /// <returns></returns>
        internal static PyGILState_STATE PyGILState_Ensure() => Delegates.PyGILState_Ensure();
        /// <summary>
        /// 释放全局解释器锁
        /// </summary>
        /// <param name="PyGILState_STATE"></param>
        internal static void PyGILState_Release(PyGILState_STATE state) => Delegates.PyGILState_Release(state);

        /// <summary>
        /// 释放 GIL 并返回当前线程状态
        /// </summary>
        /// <returns></returns>
        internal static PyThreadState PyEval_SaveThread() => Delegates.PyEval_SaveThread();
        /// <summary>
        /// 重新获取 GIL 并恢复线程状态
        /// </summary>
        /// <param name="state"></param>
        internal static void PyEval_RestoreThread(PyThreadState state) => Delegates.PyEval_RestoreThread(state);


        // ==========
        /// <summary>
        /// 编译标志
        /// <para>指定编译器用 UTF-8，并忽略源码里的编码 cookie 注释</para>
        /// </summary>
        private static readonly PyCompilerFlags CompilerFlagUTF8 = PyCompilerFlags.PyCF_IGNORE_COOKIE | PyCompilerFlags.PyCF_SOURCE_IS_UTF8;

        /// <summary>
        /// 运行代码字符串，main 全局
        /// </summary>
        /// <returns>int: 0 表示成功</returns>
        internal static int PyRun_SimpleStringFlags(StrPtr command) => Delegates.PyRun_SimpleStringFlags(command, CompilerFlagUTF8);
        /// <summary>
        /// 运行表达式/语句块，指定 globals/locals
        /// </summary>
        /// <returns>PyObject*</returns>
        internal static NewReference PyRun_StringFlags(StrPtr str, RunStartType start, BorrowedReference globals, BorrowedReference locals) => Delegates.PyRun_StringFlags(str, start, globals, locals, CompilerFlagUTF8);

        /// <summary>
        /// 解析并编译 str 中的 Python 源代码，返回代码对象
        /// </summary>
        /// <param name="str"></param>
        /// <param name="filename"></param>
        /// <param name="start"></param>
        /// <param name="flags"></param>
        /// <returns></returns>
        internal static NewReference Py_CompileStringFlags(StrPtr str, string filename, RunStartType start) => Delegates.Py_CompileStringFlags(str, filename, start, CompilerFlagUTF8);
        /// <summary>
        /// 对一个预编译的代码对象求值
        /// </summary>
        /// <param name="co"></param>
        /// <param name="globals"></param>
        /// <param name="locals"></param>
        /// <returns></returns>
        internal static NewReference PyEval_EvalCode(NewReference co, BorrowedReference globals, BorrowedReference locals) => Delegates.PyEval_EvalCode(co, globals, locals);


        // ==========
        /// <summary>
        /// 创建对象
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        internal static NewReference Py_BuildValue(string str, StrPtr val) => Delegates.Py_BuildValue(str, val);


        /// <summary>
        /// 导入模块
        /// <para>https://docs.python.org/zh-cn/3.13/c-api/import.html#c.PyImport_ImportModule</para>
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        internal static NewReference PyImport_ImportModule(string name) => Delegates.PyImport_ImportModule(name);

        internal static NewReference PyImport_Import(BorrowedReference name) => Delegates.PyImport_Import(name);

        /// <summary>
        /// 从指定的代码字符串加载模块
        /// </summary>
        /// <param name="name"></param>
        /// <param name="code"></param>
        /// <returns></returns>
        internal static NewReference PyImport_ExecCodeModule(string name, BorrowedReference code) => Delegates.PyImport_ExecCodeModule(name, code);

        /// <summary>
        /// 获取模块管理的字典(即 sys.modules)
        /// </summary>
        /// <returns></returns>
        internal static BorrowedReference PyImport_GetModuleDict() => Delegates.PyImport_GetModuleDict();

        /// <summary>
        /// 获取模块，如果不存在则创建
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        internal static BorrowedReference PyImport_AddModule(string name) => Delegates.PyImport_AddModule(name);

        /// <summary>
        /// 创建模块
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        internal static NewReference PyModule_New(string name) => Delegates.PyModule_New(name);

        /// <summary>
        /// 添加对象到模块
        /// </summary>
        /// <param name="module"></param>
        /// <param name="name"></param>
        /// <param name="obj"></param>
        internal static int PyModule_AddObject(BorrowedReference module, string name, BorrowedReference obj) => Delegates.PyModule_AddObject(module, name, obj);
        /// <summary>
        /// 获取模块字典
        /// </summary>
        internal static BorrowedReference PyModule_GetDict(BorrowedReference module) => Delegates.PyModule_GetDict(module);
        /// <summary>
        /// 获取模块名称
        /// </summary>
        /// <param name="module"></param>
        /// <returns></returns>
        internal static string PyModule_GetName(BorrowedReference module) => Delegates.PyModule_GetName(module);


        // ==========
        /// <summary>
        /// 获取内置函数的字典
        /// </summary>
        /// <returns></returns>
        internal static BorrowedReference PyEval_GetBuiltins() => Delegates.PyEval_GetBuiltins();
        /// <summary>
        /// 获取全局变量字典
        /// </summary>
        /// <returns></returns>
        internal static BorrowedReference PyEval_GetGlobals() => Delegates.PyEval_GetGlobals();
        /// <summary>
        /// 获取局部变量字典
        /// </summary>
        /// <returns></returns>
        internal static BorrowedReference PyEval_GetLocals() => Delegates.PyEval_GetLocals();


        /// <summary>
        /// 创建字典对象
        /// </summary>
        /// <returns></returns>
        internal static NewReference PyDict_New() => Delegates.PyDict_New();
        /// <summary>
        /// 获取字典中指定键的值
        /// </summary>
        /// <param name="pointer"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        internal static BorrowedReference PyDict_GetItemString(BorrowedReference pointer, string key) => Delegates.PyDict_GetItemString(pointer, key);
        /// <summary>
        /// 设置字典中指定键的值
        /// </summary>
        /// <param name="pointer"></param>
        /// <param name="key"></param>
        /// <param name="val"></param>
        /// <returns></returns>
        internal static int PyDict_SetItemString(BorrowedReference pointer, string key, BorrowedReference val) => Delegates.PyDict_SetItemString(pointer, key, val);
        /// <summary>
        /// 获取字典所有项
        /// </summary>
        /// <param name="pointer"></param>
        /// <returns>元组列表</returns>
        internal static NewReference PyDict_Items(BorrowedReference pointer) => Delegates.PyDict_Items(pointer);
        internal static NewReference PyDict_Keys(BorrowedReference pointer) => Delegates.PyDict_Keys(pointer);
        internal static NewReference PyDict_Values(BorrowedReference pointer) => Delegates.PyDict_Values(pointer);
        internal static bool PyDict_Update(BorrowedReference a, BorrowedReference b) => Delegates.PyDict_Update(a, b) != -1;
        internal static void PyDict_Clear(BorrowedReference pointer) => Delegates.PyDict_Clear(pointer);
        internal static nint PyDict_Size(BorrowedReference pointer) => Delegates.PyDict_Size(pointer);

        /// <summary>
        /// 创建列表对象
        /// </summary>
        /// <param name="len"></param>
        /// <returns></returns>
        internal static NewReference PyList_New(nint len) => Delegates.PyList_New(len);
        /// <summary>
        /// 获取列表对象指定索引的元素
        /// </summary>
        /// <param name="list"></param>
        /// <param name="index"></param>
        /// <returns></returns>
        internal static NewReference PyList_GetItem(BorrowedReference list, nint index) => Delegates.PyList_GetItem(list, index);
        /// <summary>
        /// 设置列表对象指定索引的元素
        /// </summary>
        /// <param name="list"></param>
        /// <param name="index"></param>
        /// <param name="item"></param>
        /// <returns></returns>
        internal static int PyList_SetItem(BorrowedReference list, nint index, BorrowedReference item) => Delegates.PyList_SetItem(list, index, item);
        /// <summary>
        /// 向列表对象末尾追加一个元素
        /// </summary>
        /// <param name="list"></param>
        /// <param name="item"></param>
        /// <returns></returns>
        internal static int PyList_Append(BorrowedReference list, BorrowedReference item) => Delegates.PyList_Append(list, item);
        /// <summary>
        /// 在列表对象指定索引处插入一个元素
        /// </summary>
        /// <param name="list"></param>
        /// <param name="index"></param>
        /// <param name="item"></param>
        /// <returns></returns>
        internal static int PyList_Insert(BorrowedReference list, nint index, BorrowedReference item) => Delegates.PyList_Insert(list, index, item);
        /// <summary>
        /// 反转列表对象中的元素顺序
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        internal static int PyList_Reverse(BorrowedReference list) => Delegates.PyList_Reverse(list);
        /// <summary>
        /// 对列表对象中的元素进行排序
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        internal static int PyList_Sort(BorrowedReference list) => Delegates.PyList_Sort(list);


        /// <summary>
        /// 创建元组对象
        /// </summary>
        /// <returns></returns>
        internal static NewReference PyTuple_New(nint len) => Delegates.PyTuple_New(len);

        /// <summary>
        /// 设置元组对象中指定索引的值
        /// </summary>
        /// <param name="p"></param>
        /// <param name="index"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        internal static bool PyTuple_SetItem(BorrowedReference p, nint index, StrongReference value) => Delegates.PyTuple_SetItem(p, index, value) == 0;



        // ==========
        internal static bool PyIter_Check(BorrowedReference op) => Delegates.PyIter_Check(op) != 0;
        internal static NewReference PyIter_Next(BorrowedReference op) => Delegates.PyIter_Next(op);

        /// <summary>
        /// 判断序列是否包含指定项
        /// </summary>
        /// <param name="op"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        internal static bool PySequence_Contains(BorrowedReference op, BorrowedReference value) => Delegates.PySequence_Contains(op, value) == 1;
        /// <summary>
        /// 获取序列中指定项的索引
        /// </summary>
        /// <param name="op"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        internal static nint PySequence_Index(BorrowedReference op, BorrowedReference value) => Delegates.PySequence_Index(op, value);


        // ==========
        /// <summary>
        /// 获取 UTF8 字符串
        /// <para>https://docs.python.org/zh-cn/3.13/c-api/unicode.html#c.PyUnicode_AsUTF8</para>
        /// </summary>
        /// <param name="unicode"></param>
        /// <returns>char*</returns>
        internal static IntPtr PyUnicode_AsUTF8(BorrowedReference unicode) => Delegates.PyUnicode_AsUTF8(unicode);

        /// <summary>
        /// 创建字符串对象
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        internal static NewReference PyUnicode_FromString(StrPtr str) => Delegates.PyUnicode_FromString(str);

        /// <summary>
        /// 获取字符串（Python 2.x）
        /// </summary>
        /// <param name="op"></param>
        /// <returns>char*</returns>
        internal static IntPtr PyString_AsString(BorrowedReference op) => Delegates.PyString_AsString(op);

        /// <summary>
        /// 创建字符串对象（Python 2.x）
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        internal static NewReference PyString_FromString(StrPtr str) => Delegates.PyString_FromString(str);
        //internal static NewReference PyString_FromString(StrPtr str)
        //{
        //    int byteorder = BitConverter.IsLittleEndian ? -1 : 1;
        //    int* byteorderPtr = &byteorder;
        //    fixed (char* ptr = value)
        //    return Delegates.PyUnicode_DecodeUTF16(
        //        (IntPtr)ptr,
        //        value.Length * sizeof(Char),
        //        IntPtr.Zero,
        //        (IntPtr)byteorderPtr
        //    );
        //}


        // ==========
        /// <summary>
        /// 按指定的编码转 Bytes 对象
        /// <para>https://docs.python.org/zh-cn/3.13/c-api/unicode.html#c.PyUnicode_AsEncodedString</para>
        /// <para>https://docs.python.org/zh-cn/3.13/library/codecs.html#error-handlers</para>
        /// </summary>
        /// <param name="unicode"></param>
        /// <param name="encoding"></param>
        /// <param name="errors"></param>
        /// <returns></returns>
        internal static NewReference PyUnicode_AsEncodedString(BorrowedReference unicode, string encoding) => Delegates.PyUnicode_AsEncodedString(unicode, encoding, "strict");
        /// <summary>
        /// 按指定的编码获取字符串
        /// </summary>
        /// <param name="str"></param>
        /// <param name="size"></param>
        /// <param name="encoding"></param>
        /// <param name="errors"></param>
        /// <returns></returns>
        internal static NewReference PyUnicode_Decode(StrPtr str, string encoding = "utf-8") => Delegates.PyUnicode_Decode(str, str.ByteCount, encoding, "strict");

        /// <summary>
        /// Windows MBCS (Multi-Byte Character Set) 编码
        /// </summary>
        /// <param name="unicode"></param>
        /// <returns></returns>
        internal static NewReference PyUnicode_AsMBCSString(BorrowedReference unicode) => Delegates.PyUnicode_AsMBCSString(unicode);
        internal static NewReference PyUnicode_DecodeMBCS(StrPtr str) => Delegates.PyUnicode_DecodeMBCS(str, str.ByteCount, "strict");


        // ==========
        /// <summary>
        /// 转为 UTF-8 编码 Bytes 对象（相当于 Python 中的 b"..."）
        /// </summary>
        /// <param name="unicode"></param>
        /// <returns></returns>
        internal static IntPtr PyUnicode_AsUTF8String(BorrowedReference unicode) => Delegates.PyUnicode_AsUTF8String(unicode);
        /// <summary>
        /// 转为 UTF-16 BOM 编码 Bytes 对象
        /// </summary>
        /// <param name="unicode"></param>
        /// <returns></returns>
        internal static IntPtr PyUnicode_AsUTF16String(BorrowedReference unicode) => Delegates.PyUnicode_AsUTF16String(unicode);
        /// <summary>
        /// 获取 Bytes 对象的大小
        /// </summary>
        /// <param name="op"></param>
        /// <returns></returns>
        internal static nint PyBytes_Size(BorrowedReference op) => Delegates.PyBytes_Size(op);
        /// <summary>
        /// 获取 Bytes 对象的内容（char*）
        /// </summary>
        /// <param name="op"></param>
        /// <returns></returns>
        internal static IntPtr PyBytes_AsString(BorrowedReference op) => Delegates.PyBytes_AsString(op);

        // ==========
        #region 数值类型
        /// <summary>
        /// 创建整数对象（对应 C 类型 long long，64 位有符号整数）
        /// </summary>
        /// <param name="value">64 位有符号整数（long）</param>
        internal static NewReference PyLong_FromLongLong(long value) => Delegates.PyLong_FromLongLong(value);
        /// <summary>
        /// 将 Python 整数对象转换为 C# 有符号 ssize_t（平台相关：64 位或 32 位）
        /// </summary>
        /// <param name="value">Python 整数对象</param>
        /// <returns>有符号整数（nint，通常为 64 位或 32 位）</returns>
        internal static nint PyLong_AsSignedSize_t(BorrowedReference value) => Delegates.PyLong_AsSsize_t(value);
        /// <summary>
        /// 将 Python 整数对象转换为 C# 无符号 size_t（平台相关：64 位或 32 位）
        /// </summary>
        /// <param name="value">Python 整数对象</param>
        /// <returns>无符号整数（nuint，通常为 64 位或 32 位）</returns>
        internal static nuint PyLong_AsUnsignedSize_t(BorrowedReference value) => Delegates.PyLong_AsSize_t(value);


        /// <summary>
        /// 创建整数对象（对应 C 类型 unsigned long long，64 位无符号整数）
        /// </summary>
        /// <param name="value">64 位无符号整数（ulong）</param>
        internal static NewReference PyLong_FromUnsignedLongLong(ulong value) => Delegates.PyLong_FromUnsignedLongLong(value);
        /// <summary>
        /// 将 Python 整数对象转换为 C# 64 位有符号整数（long long）
        /// </summary>
        /// <param name="value">Python 整数对象（PyLongObject）</param>
        /// <returns>64 位有符号整数（long）</returns>
        internal static long PyLong_AsLongLong(BorrowedReference value) => Delegates.PyLong_AsLongLong(value);
        /// <summary>
        /// 将 Python 整数对象转换为 C# 64 位无符号整数（unsigned long long）
        /// </summary>
        /// <param name="value">Python 整数对象（PyLongObject）</param>
        /// <returns>64 位无符号整数（ulong）</returns>
        internal static ulong PyLong_AsUnsignedLongLong(BorrowedReference value) => Delegates.PyLong_AsUnsignedLongLong(value);

        /// <summary>
        /// 从字符串创建整数对象（类似 int("123", base=10)）
        /// </summary>
        internal static NewReference PyLong_FromString(StrPtr str, IntPtr pend, int thebase) => Delegates.PyLong_FromString(str, pend, thebase);



        /// <summary>
        /// 创建浮点对象（对应 C 类型 double，64 位浮点数）
        /// </summary>
        /// <param name="value">64 位浮点数（double）</param>
        /// <returns>Python 浮点对象</returns>
        internal static NewReference PyFloat_FromDouble(double value) => Delegates.PyFloat_FromDouble(value);
        /// <summary>
        /// 从字符串创建 Python 浮点对象（类似 float("3.14")）
        /// </summary>
        /// <param name="value">Python 字符串对象（PyUnicodeObject）</param>
        /// <returns>Python 浮点对象</returns>
        internal static NewReference PyFloat_FromString(BorrowedReference value) => Delegates.PyFloat_FromString(value);
        /// <summary>
        /// 将 Python 浮点对象转换为 C# 64 位浮点数（double）
        /// </summary>
        /// <param name="pyfloat">Python 浮点对象（PyFloatObject）</param>
        /// <returns>64 位浮点数（double）</returns>
        internal static double PyFloat_AsDouble(BorrowedReference pyfloat) => Delegates.PyFloat_AsDouble(pyfloat);

        #endregion


        #region 数值运算
        /// <summary>
        /// 运算对象相加
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Add(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Add(o1, o2);
        /// <summary>
        /// 运算对象相减
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Subtract(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Subtract(o1, o2);
        /// <summary>
        /// 运算对象相乘
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Multiply(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Multiply(o1, o2);
        /// <summary>
        /// 运算对象相除
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_TrueDivide(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_TrueDivide(o1, o2);

        /// <summary>
        /// 运算对象按位与
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_And(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_And(o1, o2);
        /// <summary>
        /// 运算对象按位异或
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Xor(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Xor(o1, o2);
        /// <summary>
        /// 运算对象按位或
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Or(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Or(o1, o2);

        /// <summary>
        /// 运算对象左移
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Lshift(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Lshift(o1, o2);
        /// <summary>
        /// 运算对象右移
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Rshift(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Rshift(o1, o2);

        /// <summary>
        /// 运算对象求幂
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Power(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Power(o1, o2);
        /// <summary>
        /// 运算对象求余
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Remainder(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_Remainder(o1, o2);

        internal static NewReference PyNumber_InPlaceAdd(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceAdd(o1, o2);
        internal static NewReference PyNumber_InPlaceSubtract(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceSubtract(o1, o2);
        internal static NewReference PyNumber_InPlaceMultiply(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceMultiply(o1, o2);
        internal static NewReference PyNumber_InPlaceTrueDivide(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceTrueDivide(o1, o2);


        internal static NewReference PyNumber_InPlaceAnd(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceAnd(o1, o2);
        internal static NewReference PyNumber_InPlaceXor(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceXor(o1, o2);
        internal static NewReference PyNumber_InPlaceOr(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceOr(o1, o2);


        internal static NewReference PyNumber_InPlaceLshift(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceLshift(o1, o2);
        internal static NewReference PyNumber_InPlaceRshift(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceRshift(o1, o2);


        internal static NewReference PyNumber_InPlacePower(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlacePower(o1, o2);
        internal static NewReference PyNumber_InPlaceRemainder(BorrowedReference o1, BorrowedReference o2) => Delegates.PyNumber_InPlaceRemainder(o1, o2);

        /// <summary>
        /// 运算对象取负
        /// </summary>
        /// <param name="o1"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Negative(BorrowedReference o1) => Delegates.PyNumber_Negative(o1);
        /// <summary>
        /// 运算对象取正
        /// </summary>
        /// <param name="o1"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Positive(BorrowedReference o1) => Delegates.PyNumber_Positive(o1);

        /// <summary>
        /// 运算对象取反
        /// </summary>
        /// <param name="o1"></param>
        /// <returns></returns>
        internal static NewReference PyNumber_Invert(BorrowedReference o1) => Delegates.PyNumber_Invert(o1);
        #endregion


        // ==========
        /// <summary>
        /// 判断对象是否为可调对象
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        internal static bool PyCallable_Check(BorrowedReference obj) => Delegates.PyCallable_Check(obj) == 1;
        /// <summary>
        /// 调用对象的方法
        /// <para>https://docs.python.org/zh-cn/3.13/c-api/call.html#object-calling-api</para>
        /// </summary>
        /// <param name="callable"></param>
        /// <param name="args">参数元组</param>
        /// <param name="kwargs">关键字参数字典，可为 null</param>
        /// <returns></returns>
        internal static NewReference PyObject_Call(BorrowedReference callable, BorrowedReference args, BorrowedReference kwargs) => Delegates.PyObject_Call(callable, args, kwargs);

        /// <summary>
        /// 调用对象的方法
        /// </summary>
        /// <param name="callable"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        internal static NewReference PyObject_CallObject(BorrowedReference callable, BorrowedReference args) => Delegates.PyObject_CallObject(callable, args);


        /// <summary>
        /// 获取对象字符串
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        internal static NewReference PyObject_Str(BorrowedReference op) => Delegates.PyObject_Str(op);

        /// <summary>
        /// 获取对象类型（type(Obj)）
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        internal static NewReference PyObject_Type(BorrowedReference op) => Delegates.PyObject_Type(op);

        /// <summary>
        /// 比较对象
        /// <para>-1: 异常, 0: false, 1: true</para>
        /// </summary>
        /// <param name="o1"></param>
        /// <param name="o2"></param>
        /// <param name="opid"></param>
        /// <returns></returns>
        internal static int PyObject_RichCompareBool(BorrowedReference o1, BorrowedReference o2, PyCompareOp opid) => Delegates.PyObject_RichCompareBool(o1, o2, (int)opid);
        internal static nint PyObject_Hash(BorrowedReference op) => Delegates.PyObject_Hash(op);

        internal static int PyObject_IsTrue(BorrowedReference o) => Delegates.PyObject_IsTrue(o);
        internal static int PyObject_Not(BorrowedReference o) => Delegates.PyObject_Not(o);


        /// <summary>
        /// 检查对象是否为指定类型的子类
        /// </summary>
        /// <param name="o"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        internal static bool PyType_IsSubtype(BorrowedReference op, BorrowedReference type) => Delegates.PyType_IsSubtype(op, type);

        /// <summary>
        /// 检查对象是否为指定类型或其子类型
        /// </summary>
        /// <param name="op"></param>
        /// <param name="type"></param>
        /// <param name="OrSubType"></param>
        /// <returns></returns>
        internal static bool PyObject_TypeCheck(BorrowedReference op, BorrowedReference type, bool OrSubType = true)
        {
            if (op.IsNull) return false;
            var t = PyObject_Type(op).ToBorrowRef();

            return OrSubType ? t == type || PyType_IsSubtype(t, type) : t == type;
        }


        internal static bool PyObject_HasAttrString(BorrowedReference op, string attr_name) => Delegates.PyObject_HasAttrString(op, new StrPtr(attr_name)) != 0;
        /// <summary>
        /// 获取对象指定属性名的值
        /// </summary>
        /// <param name="o"></param>
        /// <param name="attr_name"></param>
        /// <returns></returns>
        internal static NewReference PyObject_GetAttrString(BorrowedReference op, string attr_name) => Delegates.PyObject_GetAttrString(op, attr_name);
        internal static bool PyObject_SetAttrString(BorrowedReference op, string attr_name, BorrowedReference value) => Delegates.PyObject_SetAttrString(op, attr_name, value) != -1;
        internal static bool PyObject_DelAttrString(BorrowedReference op, string attr_name) => Delegates.PyObject_SetAttrString(op, attr_name, null) != -1;

        internal static NewReference PyObject_GetItem(BorrowedReference op, BorrowedReference key) => Delegates.PyObject_GetItem(op, key);
        internal static bool PyObject_SetItem(BorrowedReference op, BorrowedReference key, BorrowedReference value) => Delegates.PyObject_SetItem(op, key, value) != -1;
        internal static bool PyObject_DelItem(BorrowedReference op, BorrowedReference key) => Delegates.PyObject_DelItem(op, key) != -1;
        /// <summary>
        /// 获取对象长度，如果对象支持序列和映射，则返回序列长度
        /// </summary>
        /// <param name="op"></param>
        /// <returns></returns>
        internal static nint PyObject_Length(BorrowedReference op) => Delegates.PyObject_Length(op);
        internal static NewReference PyObject_GetIter(BorrowedReference op) => Delegates.PyObject_GetIter(op);
        internal static bool PyMapping_HasKey(BorrowedReference op, BorrowedReference key) => Delegates.PyMapping_HasKey(op, key) != 0;


        // ==========
        /// <summary>
        /// 如果有错误，则打印并清除
        /// </summary>
        internal static void PyErr_Print() => Delegates.PyErr_Print();
        /// <summary>
        /// 清除错误
        /// <para>类似 try ... except: pass</para>
        /// </summary>
        internal static void PyErr_Clear() => Delegates.PyErr_Clear();
        /// <summary>
        /// 设置错误信息
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        internal static void PyErr_SetString(BorrowedReference type, StrPtr value) => Delegates.PyErr_SetString(type, value);

        //internal static void PyErr_SetObject(BorrowedReference type, BorrowedReference value) => Delegates.PyErr_SetObject(type, value);
        //internal static void PyErr_SetNone(BorrowedReference type) => Delegates.PyErr_SetNone(type);
        //internal static void PyErr_SetFromErrno(BorrowedReference type) => Delegates.PyErr_SetFromErrno(type);
        //internal static void PyErr_SetFromErrnoWithFilenameObject(BorrowedReference type, BorrowedReference filename) => Delegates.PyErr_SetFromErrnoWithFilenameObject(type, filename);
        //internal static void PyErr_SetFromErrnoWithFilename(BorrowedReference type, string filename) => Delegates.PyErr_SetFromErrnoWithFilename(type, filename);
        //internal static void PyErr_Restore(BorrowedReference type, BorrowedReference value, BorrowedReference traceback) => Delegates.PyErr_Restore(type, value, traceback);

        /// <summary>
        /// 判断是否有错误
        /// </summary>
        /// <returns></returns>
        internal static BorrowedReference PyErr_Occurred() => Delegates.PyErr_Occurred();
        /// <summary>
        /// 获取并清除错误信息
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        /// <param name="traceback"></param>
        internal static void PyErr_Fetch(out NewReference type, out NewReference value, out NewReference traceback) => Delegates.PyErr_Fetch(out type, out value, out traceback);

        internal static void PyErr_NormalizeException(ref NewReference type, ref NewReference val, ref NewReference tb) => Delegates.PyErr_NormalizeException(ref type, ref val, ref tb);
        internal static NewReference PyException_GetTraceback(BorrowedReference Exception) => Delegates.PyException_GetTraceback(Exception);


        /// <summary>
        /// 自定义异常类型
        /// </summary>
        /// <param name="name"></param>
        /// <param name="thebase"></param>
        /// <param name="dict"></param>
        /// <returns></returns>
        internal static NewReference PyErr_NewException(StrPtr name, BorrowedReference thebase, BorrowedReference dict) => Delegates.PyErr_NewException(name, thebase, dict);


        // ==========
        /// <summary>
        /// 打印字符串
        /// <para>------------------------------------------------------------</para>
        /// <para>必须加换行才显示</para>
        /// <para>中文需要转 UTF8，否则打印不显示</para>
        /// <para>低版本末尾需要加 \0，否则会崩溃</para>
        /// </summary>
        /// <param name="format"></param>
        internal static void PySys_WriteStdout(string format) => Delegates.PySys_WriteStdout(new StrPtr(format + "\n" + "\0"));



        // ==================================================
        internal static class Delegates
        {
            // internal static void InitAPI()
            static Delegates()
            {
                if (!File.Exists(_PythonDll))
                {
                    throw new FileNotFoundException($"Python Dll 不存在: {_PythonDll}");
                }

                // ==========
                Py_InitializeEx = WindowsLoader.GetFuncByName<Delegate_Py_InitializeEx>(nameof(Py_InitializeEx), _PythonDll);
                Py_IsInitialized = WindowsLoader.GetFuncByName<Delegate_Py_IsInitialized>(nameof(Py_IsInitialized), _PythonDll);
                Py_Finalize = WindowsLoader.GetFuncByName<Delegate_Py_Finalize>(nameof(Py_Finalize), _PythonDll);
                Py_IncRef = WindowsLoader.GetFuncByName<Delegate_Py_IncRef>(nameof(Py_IncRef), _PythonDll);
                Py_DecRef = WindowsLoader.GetFuncByName<Delegate_Py_DecRef>(nameof(Py_DecRef), _PythonDll);


                //Py_NoSiteFlag = (int)WindowsLoader.GetFunction(WindowsLoader.Load(_PythonDll), nameof(Py_NoSiteFlag));
                Py_GetPythonHome = WindowsLoader.GetFuncByName<Delegate_Py_GetPythonHome>(nameof(Py_GetPythonHome), _PythonDll);
                Py_SetPythonHome = WindowsLoader.GetFuncByName<Delegate_Py_SetPythonHome>(nameof(Py_SetPythonHome), _PythonDll);
                PySys_SetPath = WindowsLoader.GetFuncByName<Delegate_PySys_SetPath>(nameof(PySys_SetPath), _PythonDll);
                Py_GetPath = WindowsLoader.GetFuncByName<Delegate_Py_GetPath>(nameof(Py_GetPath), _PythonDll);
                if (_PythonVersion.Major >= 3 && _PythonVersion.Minor >= 2) Py_SetPath = WindowsLoader.GetFuncByName<Delegate_Py_SetPath>(nameof(Py_SetPath), _PythonDll);

                PyGILState_Ensure = WindowsLoader.GetFuncByName<Delegate_PyGILState_Ensure>(nameof(PyGILState_Ensure), _PythonDll);
                PyGILState_Release = WindowsLoader.GetFuncByName<Delegate_PyGILState_Release>(nameof(PyGILState_Release), _PythonDll);
                PyEval_SaveThread = WindowsLoader.GetFuncByName<Delegate_PyEval_SaveThread>(nameof(PyEval_SaveThread), _PythonDll);
                PyEval_RestoreThread = WindowsLoader.GetFuncByName<Delegate_PyEval_RestoreThread>(nameof(PyEval_RestoreThread), _PythonDll);

                PyRun_SimpleStringFlags = WindowsLoader.GetFuncByName<Delegate_PyRun_SimpleStringFlags>(nameof(PyRun_SimpleStringFlags), _PythonDll);
                PyRun_StringFlags = WindowsLoader.GetFuncByName<Delegate_PyRun_StringFlags>(nameof(PyRun_StringFlags), _PythonDll);
                Py_CompileStringFlags = WindowsLoader.GetFuncByName<Delegate_Py_CompileStringFlags>(nameof(Py_CompileStringFlags), _PythonDll);
                PyEval_EvalCode = WindowsLoader.GetFuncByName<Delegate_PyEval_EvalCode>(nameof(PyEval_EvalCode), _PythonDll);


                Py_BuildValue = WindowsLoader.GetFuncByName<Delegate_Py_BuildValue>(nameof(Py_BuildValue), _PythonDll);
                PyModule_New = WindowsLoader.GetFuncByName<Delegate_PyModule_New>(nameof(PyModule_New), _PythonDll);
                PyImport_AddModule = WindowsLoader.GetFuncByName<Delegate_PyImport_AddModule>(nameof(PyImport_AddModule), _PythonDll);
                PyImport_ImportModule = WindowsLoader.GetFuncByName<Delegate_PyImport_ImportModule>(nameof(PyImport_ImportModule), _PythonDll);
                PyImport_Import = WindowsLoader.GetFuncByName<Delegate_PyImport_Import>(nameof(PyImport_Import), _PythonDll);
                PyImport_ExecCodeModule = WindowsLoader.GetFuncByName<Delegate_PyImport_ExecCodeModule>(nameof(PyImport_ExecCodeModule), _PythonDll);
                PyImport_GetModuleDict = WindowsLoader.GetFuncByName<Delegate_PyImport_GetModuleDict>(nameof(PyImport_GetModuleDict), _PythonDll);

                PyModule_AddObject = WindowsLoader.GetFuncByName<Delegate_PyModule_AddObject>(nameof(PyModule_AddObject), _PythonDll);
                PyModule_GetDict = WindowsLoader.GetFuncByName<Delegate_PyModule_GetDict>(nameof(PyModule_GetDict), _PythonDll);
                PyModule_GetName = WindowsLoader.GetFuncByName<Delegate_PyModule_GetName>(nameof(PyModule_GetName), _PythonDll);

                PyEval_GetGlobals = WindowsLoader.GetFuncByName<Delegate_PyEval_GetGlobals>(nameof(PyEval_GetGlobals), _PythonDll);
                PyEval_GetLocals = WindowsLoader.GetFuncByName<Delegate_PyEval_GetLocals>(nameof(PyEval_GetLocals), _PythonDll);
                PyEval_GetBuiltins = WindowsLoader.GetFuncByName<Delegate_PyEval_GetBuiltins>(nameof(PyEval_GetBuiltins), _PythonDll);


                if (_PythonVersion.Major >= 3)
                {
                    PyUnicode_AsEncodedString = WindowsLoader.GetFuncByName<Delegate_PyUnicode_AsEncodedString>(nameof(PyUnicode_AsEncodedString), _PythonDll);
                    PyUnicode_Decode = WindowsLoader.GetFuncByName<Delegate_PyUnicode_Decode>(nameof(PyUnicode_Decode), _PythonDll);

                    PyUnicode_AsUTF8 = WindowsLoader.GetFuncByName<Delegate_PyUnicode_AsUTF8>(nameof(PyUnicode_AsUTF8), _PythonDll);
                    PyUnicode_FromString = WindowsLoader.GetFuncByName<Delegate_PyUnicode_FromString>(nameof(PyUnicode_FromString), _PythonDll);

                    //PyUnicode_AsUTF8String = WindowsLoader.GetFuncByName<Delegate_PyUnicode_AsUTF8String>(nameof(PyUnicode_AsUTF8String), _PythonDll);

                    //PyUnicode_AsUTF16String = WindowsLoader.GetFuncByName<Delegate_PyUnicode_AsUTF16String>(nameof(PyUnicode_AsUTF16String), _PythonDll);
                    //PyBytes_Size = WindowsLoader.GetFuncByName<Delegate_PyBytes_Size>(nameof(PyBytes_Size), _PythonDll);
                    //PyBytes_AsString = WindowsLoader.GetFuncByName<Delegate_PyBytes_AsString>(nameof(PyBytes_AsString), _PythonDll);
                }
                else
                {
                    PyString_AsString = WindowsLoader.GetFuncByName<Delegate_PyString_AsString>(nameof(PyString_AsString), _PythonDll);
                    PyString_FromString = WindowsLoader.GetFuncByName<Delegate_PyString_FromString>(nameof(PyString_FromString), _PythonDll);

                }

                PyUnicode_DecodeMBCS = WindowsLoader.GetFuncByName<Delegate_PyUnicode_DecodeMBCS>(nameof(PyUnicode_DecodeMBCS), _PythonDll);
                PyUnicode_AsMBCSString = WindowsLoader.GetFuncByName<Delegate_PyUnicode_AsMBCSString>(nameof(PyUnicode_AsMBCSString), _PythonDll);

                PyDict_New = WindowsLoader.GetFuncByName<Delegate_PyDict_New>(nameof(PyDict_New), _PythonDll);
                PyDict_GetItemString = WindowsLoader.GetFuncByName<Delegate_PyDict_GetItemString>(nameof(PyDict_GetItemString), _PythonDll);
                PyDict_SetItemString = WindowsLoader.GetFuncByName<Delegate_PyDict_SetItemString>(nameof(PyDict_SetItemString), _PythonDll);
                PyDict_Items = WindowsLoader.GetFuncByName<Delegate_PyDict_Items>(nameof(PyDict_Items), _PythonDll);
                PyDict_Keys = WindowsLoader.GetFuncByName<Delegate_PyDict_Keys>(nameof(PyDict_Keys), _PythonDll);
                PyDict_Values = WindowsLoader.GetFuncByName<Delegate_PyDict_Values>(nameof(PyDict_Values), _PythonDll);
                PyDict_Update = WindowsLoader.GetFuncByName<Delegate_PyDict_Update>(nameof(PyDict_Update), _PythonDll);
                PyDict_Clear = WindowsLoader.GetFuncByName<Delegate_PyDict_Clear>(nameof(PyDict_Clear), _PythonDll);
                PyDict_Size = WindowsLoader.GetFuncByName<Delegate_PyDict_Size>(nameof(PyDict_Size), _PythonDll);

                PyList_New = WindowsLoader.GetFuncByName<Delegate_PyList_New>(nameof(PyList_New), _PythonDll);
                PyList_GetItem = WindowsLoader.GetFuncByName<Delegate_PyList_GetItem>(nameof(PyList_GetItem), _PythonDll);
                PyList_SetItem = WindowsLoader.GetFuncByName<Delegate_PyList_SetItem>(nameof(PyList_SetItem), _PythonDll);
                PyList_Append = WindowsLoader.GetFuncByName<Delegate_PyList_Append>(nameof(PyList_Append), _PythonDll);
                PyList_Insert = WindowsLoader.GetFuncByName<Delegate_PyList_Insert>(nameof(PyList_Insert), _PythonDll);
                PyList_Reverse = WindowsLoader.GetFuncByName<Delegate_PyList_Reverse>(nameof(PyList_Reverse), _PythonDll);
                PyList_Sort = WindowsLoader.GetFuncByName<Delegate_PyList_Sort>(nameof(PyList_Sort), _PythonDll);


                PyTuple_New = WindowsLoader.GetFuncByName<Delegate_PyTuple_New>(nameof(PyTuple_New), _PythonDll);
                PyTuple_SetItem = WindowsLoader.GetFuncByName<Delegate_PyTuple_SetItem>(nameof(PyTuple_SetItem), _PythonDll);


                if (_PythonVersion.Major >= 3 && _PythonVersion.Minor >= 8) PyIter_Check = WindowsLoader.GetFuncByName<Delegate_PyIter_Check>(nameof(PyIter_Check), _PythonDll);
                PyIter_Next = WindowsLoader.GetFuncByName<Delegate_PyIter_Next>(nameof(PyIter_Next), _PythonDll);
                PySequence_Contains = WindowsLoader.GetFuncByName<Delegate_PySequence_Contains>(nameof(PySequence_Contains), _PythonDll);
                PySequence_Index = WindowsLoader.GetFuncByName<Delegate_PySequence_Index>(nameof(PySequence_Index), _PythonDll);

                PyCallable_Check = WindowsLoader.GetFuncByName<Delegate_PyCallable_Check>(nameof(PyCallable_Check), _PythonDll);
                PyObject_Call = WindowsLoader.GetFuncByName<Delegate_PyObject_Call>(nameof(PyObject_Call), _PythonDll);
                PyObject_CallObject = WindowsLoader.GetFuncByName<Delegate_PyObject_CallObject>(nameof(PyObject_CallObject), _PythonDll);
                PyObject_Str = WindowsLoader.GetFuncByName<Delegate_PyObject_Str>(nameof(PyObject_Str), _PythonDll);
                PyObject_Type = WindowsLoader.GetFuncByName<Delegate_PyObject_Type>(nameof(PyObject_Type), _PythonDll);
                PyType_IsSubtype = WindowsLoader.GetFuncByName<Delegate_PyType_IsSubtype>(nameof(PyType_IsSubtype), _PythonDll);
                PyObject_RichCompareBool = WindowsLoader.GetFuncByName<Delegate_PyObject_RichCompareBool>(nameof(PyObject_RichCompareBool), _PythonDll);
                PyObject_Hash = WindowsLoader.GetFuncByName<Delegate_PyObject_Hash>(nameof(PyObject_Hash), _PythonDll);
                PyObject_IsTrue = WindowsLoader.GetFuncByName<Delegate_PyObject_IsTrue>(nameof(PyObject_IsTrue), _PythonDll);
                PyObject_Not = WindowsLoader.GetFuncByName<Delegate_PyObject_Not>(nameof(PyObject_Not), _PythonDll);

                PyObject_HasAttrString = WindowsLoader.GetFuncByName<Delegate_PyObject_HasAttrString>(nameof(PyObject_HasAttrString), _PythonDll);
                PyObject_GetAttrString = WindowsLoader.GetFuncByName<Delegate_PyObject_GetAttrString>(nameof(PyObject_GetAttrString), _PythonDll);
                PyObject_SetAttrString = WindowsLoader.GetFuncByName<Delegate_PyObject_SetAttrString>(nameof(PyObject_SetAttrString), _PythonDll);
                //PyObject_DelAttrString = WindowsLoader.GetFuncByName<Delegate_PyObject_DelAttrString>(nameof(PyObject_DelAttrString), _PythonDll);

                PyObject_GetItem = WindowsLoader.GetFuncByName<Delegate_PyObject_GetItem>(nameof(PyObject_GetItem), _PythonDll);
                PyObject_SetItem = WindowsLoader.GetFuncByName<Delegate_PyObject_SetItem>(nameof(PyObject_SetItem), _PythonDll);
                PyObject_DelItem = WindowsLoader.GetFuncByName<Delegate_PyObject_DelItem>(nameof(PyObject_DelItem), _PythonDll);

                PyObject_Length = WindowsLoader.GetFuncByName<Delegate_PyObject_Length>(nameof(PyObject_Length), _PythonDll);
                PyObject_GetIter = WindowsLoader.GetFuncByName<Delegate_PyObject_GetIter>(nameof(PyObject_GetIter), _PythonDll);
                PyMapping_HasKey = WindowsLoader.GetFuncByName<Delegate_PyMapping_HasKey>(nameof(PyMapping_HasKey), _PythonDll);


                PyErr_Print = WindowsLoader.GetFuncByName<Delegate_PyErr_Print>(nameof(PyErr_Print), _PythonDll);
                PyErr_Clear = WindowsLoader.GetFuncByName<Delegate_PyErr_Clear>(nameof(PyErr_Clear), _PythonDll);
                PyErr_NewException = WindowsLoader.GetFuncByName<Delegate_PyErr_NewException>(nameof(PyErr_NewException), _PythonDll);
                PyErr_SetString = WindowsLoader.GetFuncByName<Delegate_PyErr_SetString>(nameof(PyErr_SetString), _PythonDll);
                //PyErr_SetObject = WindowsLoader.GetFuncByName<Delegate_PyErr_SetObject>(nameof(PyErr_SetObject), _PythonDll);
                PyErr_Occurred = WindowsLoader.GetFuncByName<Delegate_PyErr_Occurred>(nameof(PyErr_Occurred), _PythonDll);
                PyErr_Fetch = WindowsLoader.GetFuncByName<Delegate_PyErr_Fetch>(nameof(PyErr_Fetch), _PythonDll);
                PyErr_NormalizeException = WindowsLoader.GetFuncByName<Delegate_PyErr_NormalizeException>(nameof(PyErr_NormalizeException), _PythonDll);
                if (_PythonVersion.Major >= 3 && _PythonVersion.Minor >= 2) PyException_GetTraceback = WindowsLoader.GetFuncByName<Delegate_PyException_GetTraceback>(nameof(PyException_GetTraceback), _PythonDll);
                //PyErr_GivenExceptionMatches = WindowsLoader.GetFuncByName<Delegate_PyErr_GivenExceptionMatches>(nameof(PyErr_GivenExceptionMatches), _PythonDll);



                #region 数值

                PyLong_FromLongLong = WindowsLoader.GetFuncByName<Delegate_PyLong_FromLongLong>(nameof(PyLong_FromLongLong), _PythonDll);
                if (_PythonVersion.Major >= 3 && _PythonVersion.Minor >= 2) PyLong_AsSize_t = WindowsLoader.GetFuncByName<Delegate_PyLong_AsSize_t>(nameof(PyLong_AsSize_t), _PythonDll);
                PyLong_AsSsize_t = WindowsLoader.GetFuncByName<Delegate_PyLong_AsSsize_t>(nameof(PyLong_AsSsize_t), _PythonDll);
                PyLong_FromUnsignedLongLong = WindowsLoader.GetFuncByName<Delegate_PyLong_FromUnsignedLongLong>(nameof(PyLong_FromUnsignedLongLong), _PythonDll);
                PyLong_FromString = WindowsLoader.GetFuncByName<Delegate_PyLong_FromString>(nameof(PyLong_FromString), _PythonDll);
                PyLong_AsLongLong = WindowsLoader.GetFuncByName<Delegate_PyLong_AsLongLong>(nameof(PyLong_AsLongLong), _PythonDll);
                PyLong_AsUnsignedLongLong = WindowsLoader.GetFuncByName<Delegate_PyLong_AsUnsignedLongLong>(nameof(PyLong_AsUnsignedLongLong), _PythonDll);

                PyFloat_FromDouble = WindowsLoader.GetFuncByName<Delegate_PyFloat_FromDouble>(nameof(PyFloat_FromDouble), _PythonDll);
                PyFloat_FromString = WindowsLoader.GetFuncByName<Delegate_PyFloat_FromString>(nameof(PyFloat_FromString), _PythonDll);
                PyFloat_AsDouble = WindowsLoader.GetFuncByName<Delegate_PyFloat_AsDouble>(nameof(PyFloat_AsDouble), _PythonDll);

                #endregion

                #region 数值运算
                PyNumber_Add = WindowsLoader.GetFuncByName<Delegate_PyNumber_Add>(nameof(PyNumber_Add), _PythonDll);
                PyNumber_Subtract = WindowsLoader.GetFuncByName<Delegate_PyNumber_Subtract>(nameof(PyNumber_Subtract), _PythonDll);
                PyNumber_Multiply = WindowsLoader.GetFuncByName<Delegate_PyNumber_Multiply>(nameof(PyNumber_Multiply), _PythonDll);
                PyNumber_TrueDivide = WindowsLoader.GetFuncByName<Delegate_PyNumber_TrueDivide>(nameof(PyNumber_TrueDivide), _PythonDll);

                PyNumber_And = WindowsLoader.GetFuncByName<Delegate_PyNumber_And>(nameof(PyNumber_And), _PythonDll);
                PyNumber_Xor = WindowsLoader.GetFuncByName<Delegate_PyNumber_Xor>(nameof(PyNumber_Xor), _PythonDll);
                PyNumber_Or = WindowsLoader.GetFuncByName<Delegate_PyNumber_Or>(nameof(PyNumber_Or), _PythonDll);

                PyNumber_Lshift = WindowsLoader.GetFuncByName<Delegate_PyNumber_Lshift>(nameof(PyNumber_Lshift), _PythonDll);
                PyNumber_Rshift = WindowsLoader.GetFuncByName<Delegate_PyNumber_Rshift>(nameof(PyNumber_Rshift), _PythonDll);

                PyNumber_Power = WindowsLoader.GetFuncByName<Delegate_PyNumber_Power>(nameof(PyNumber_Power), _PythonDll);
                PyNumber_Remainder = WindowsLoader.GetFuncByName<Delegate_PyNumber_Remainder>(nameof(PyNumber_Remainder), _PythonDll);


                PyNumber_InPlaceAdd = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceAdd>(nameof(PyNumber_InPlaceAdd), _PythonDll);
                PyNumber_InPlaceSubtract = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceSubtract>(nameof(PyNumber_InPlaceSubtract), _PythonDll);
                PyNumber_InPlaceMultiply = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceMultiply>(nameof(PyNumber_InPlaceMultiply), _PythonDll);
                PyNumber_InPlaceTrueDivide = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceTrueDivide>(nameof(PyNumber_InPlaceTrueDivide), _PythonDll);

                PyNumber_InPlaceAnd = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceAnd>(nameof(PyNumber_InPlaceAnd), _PythonDll);
                PyNumber_InPlaceXor = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceXor>(nameof(PyNumber_InPlaceXor), _PythonDll);
                PyNumber_InPlaceOr = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceOr>(nameof(PyNumber_InPlaceOr), _PythonDll);

                PyNumber_InPlaceLshift = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceLshift>(nameof(PyNumber_InPlaceLshift), _PythonDll);
                PyNumber_InPlaceRshift = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceRshift>(nameof(PyNumber_InPlaceRshift), _PythonDll);

                PyNumber_InPlacePower = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlacePower>(nameof(PyNumber_InPlacePower), _PythonDll);
                PyNumber_InPlaceRemainder = WindowsLoader.GetFuncByName<Delegate_PyNumber_InPlaceRemainder>(nameof(PyNumber_InPlaceRemainder), _PythonDll);

                PyNumber_Negative = WindowsLoader.GetFuncByName<Delegate_PyNumber_Negative>(nameof(PyNumber_Negative), _PythonDll);
                PyNumber_Positive = WindowsLoader.GetFuncByName<Delegate_PyNumber_Positive>(nameof(PyNumber_Positive), _PythonDll);
                PyNumber_Invert = WindowsLoader.GetFuncByName<Delegate_PyNumber_Invert>(nameof(PyNumber_Invert), _PythonDll);
                #endregion

                PySys_WriteStdout = WindowsLoader.GetFuncByName<Delegate_PySys_WriteStdout>(nameof(PySys_WriteStdout), _PythonDll);



            }

            // ==========
            internal delegate void Delegate_Py_InitializeEx(int initsigs);
            internal static Delegate_Py_InitializeEx Py_InitializeEx;

            internal delegate int Delegate_Py_IsInitialized();
            internal static Delegate_Py_IsInitialized Py_IsInitialized;

            internal delegate void Delegate_Py_Finalize();
            internal static Delegate_Py_Finalize Py_Finalize;

            
            internal delegate void Delegate_Py_IncRef(BorrowedReference op);
            internal static Delegate_Py_IncRef Py_IncRef;
            internal delegate void Delegate_Py_DecRef(StrongReference op);
            internal static Delegate_Py_DecRef Py_DecRef;


            // ==========
            internal static int Py_NoSiteFlag;

            internal delegate IntPtr Delegate_Py_GetPythonHome();
            internal static Delegate_Py_GetPythonHome Py_GetPythonHome;
            [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)] // wchar_t*
            internal delegate void Delegate_Py_SetPythonHome(string path);
            internal static Delegate_Py_SetPythonHome Py_SetPythonHome;
            
            internal delegate IntPtr Delegate_Py_GetPath();
            internal static Delegate_Py_GetPath Py_GetPath;
            [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)] // wchar_t*
            internal delegate void Delegate_Py_SetPath(string path);
            internal static Delegate_Py_SetPath Py_SetPath;

            [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)] // wchar_t*
            internal delegate void Delegate_PySys_SetPath(string path);
            internal static Delegate_PySys_SetPath PySys_SetPath;
            

            // ==========
            internal delegate PyGILState_STATE Delegate_PyGILState_Ensure();
            internal static Delegate_PyGILState_Ensure PyGILState_Ensure;
            internal delegate void Delegate_PyGILState_Release(PyGILState_STATE state);
            internal static Delegate_PyGILState_Release PyGILState_Release;

            internal delegate PyThreadState Delegate_PyEval_SaveThread();
            internal static Delegate_PyEval_SaveThread PyEval_SaveThread;
            internal delegate void Delegate_PyEval_RestoreThread(PyThreadState state);
            internal static Delegate_PyEval_RestoreThread PyEval_RestoreThread;

            // ==========
            internal delegate int Delegate_PyRun_SimpleStringFlags(StrPtr command, in PyCompilerFlags flags);
            internal static Delegate_PyRun_SimpleStringFlags PyRun_SimpleStringFlags;

            internal delegate NewReference Delegate_PyRun_StringFlags(StrPtr str, RunStartType start, BorrowedReference globals, BorrowedReference locals, in PyCompilerFlags flags);
            internal static Delegate_PyRun_StringFlags PyRun_StringFlags;


            internal delegate NewReference Delegate_Py_CompileStringFlags(StrPtr str, string filename, RunStartType start, in PyCompilerFlags flags);
            internal static Delegate_Py_CompileStringFlags Py_CompileStringFlags;

            internal delegate NewReference Delegate_PyEval_EvalCode(NewReference co, BorrowedReference globals, BorrowedReference locals);
            internal static Delegate_PyEval_EvalCode PyEval_EvalCode;


            // ==========
            internal delegate NewReference Delegate_Py_BuildValue(string str, StrPtr val);
            internal static Delegate_Py_BuildValue Py_BuildValue;

            internal delegate NewReference Delegate_PyModule_New(string name);
            internal static Delegate_PyModule_New PyModule_New;

            internal delegate BorrowedReference Delegate_PyImport_AddModule(string name);
            internal static Delegate_PyImport_AddModule PyImport_AddModule;

            internal delegate NewReference Delegate_PyImport_ImportModule(string name);
            internal static Delegate_PyImport_ImportModule PyImport_ImportModule;

            internal delegate NewReference Delegate_PyImport_Import(BorrowedReference name);
            internal static Delegate_PyImport_Import PyImport_Import;
            
            internal delegate NewReference Delegate_PyImport_ExecCodeModule(string name, BorrowedReference code);
            internal static Delegate_PyImport_ExecCodeModule PyImport_ExecCodeModule;

            internal delegate BorrowedReference Delegate_PyImport_GetModuleDict();
            internal static Delegate_PyImport_GetModuleDict PyImport_GetModuleDict;



            internal delegate int Delegate_PyModule_AddObject(BorrowedReference module, string name, BorrowedReference value);
            internal static Delegate_PyModule_AddObject PyModule_AddObject;
            
            internal delegate BorrowedReference Delegate_PyModule_GetDict(BorrowedReference module);
            internal static Delegate_PyModule_GetDict PyModule_GetDict;
            internal delegate string Delegate_PyModule_GetName(BorrowedReference module);
            internal static Delegate_PyModule_GetName PyModule_GetName;



            internal delegate BorrowedReference Delegate_PyEval_GetGlobals();
            internal static Delegate_PyEval_GetGlobals PyEval_GetGlobals;
            internal delegate BorrowedReference Delegate_PyEval_GetLocals();
            internal static Delegate_PyEval_GetLocals PyEval_GetLocals;

            // ==========
            internal delegate int Delegate_PyCallable_Check(BorrowedReference op);
            internal static Delegate_PyCallable_Check PyCallable_Check;

            internal delegate NewReference Delegate_PyObject_Call(BorrowedReference callable, BorrowedReference args, BorrowedReference kwargs);
            internal static Delegate_PyObject_Call PyObject_Call;

            internal delegate NewReference Delegate_PyObject_CallObject(BorrowedReference callable, BorrowedReference args);
            internal static Delegate_PyObject_CallObject PyObject_CallObject;

            internal delegate NewReference Delegate_PyObject_Str(BorrowedReference op);
            internal static Delegate_PyObject_Str PyObject_Str;

            internal delegate NewReference Delegate_PyObject_Type(BorrowedReference op);
            internal static Delegate_PyObject_Type PyObject_Type;

            internal delegate bool Delegate_PyType_IsSubtype(BorrowedReference op, BorrowedReference type);
            internal static Delegate_PyType_IsSubtype PyType_IsSubtype;

            internal delegate int Delegate_PyObject_RichCompareBool(BorrowedReference op1, BorrowedReference op2, int op);
            internal static Delegate_PyObject_RichCompareBool PyObject_RichCompareBool;
            internal delegate nint Delegate_PyObject_Hash(BorrowedReference op);
            internal static Delegate_PyObject_Hash PyObject_Hash;

            internal delegate int Delegate_PyObject_IsTrue(BorrowedReference op);
            internal static Delegate_PyObject_IsTrue PyObject_IsTrue;
            internal delegate int Delegate_PyObject_Not(BorrowedReference op);
            internal static Delegate_PyObject_Not PyObject_Not;

            //internal delegate int Delegate_PyObject_IsInstance(BorrowedReference op, BorrowedReference type);
            //internal static Delegate_PyObject_IsInstance PyObject_IsInstance;


            internal delegate int Delegate_PyObject_HasAttrString(BorrowedReference op, StrPtr attr_name);
            internal static Delegate_PyObject_HasAttrString PyObject_HasAttrString;
            internal delegate NewReference Delegate_PyObject_GetAttrString(BorrowedReference op, string attr_name);
            internal static Delegate_PyObject_GetAttrString PyObject_GetAttrString;
            internal delegate int Delegate_PyObject_SetAttrString(BorrowedReference op, string attr_name, BorrowedReference value);
            internal static Delegate_PyObject_SetAttrString PyObject_SetAttrString;
            //internal delegate int Delegate_PyObject_DelAttrString(BorrowedReference op, string attr_name);
            //internal static Delegate_PyObject_DelAttrString PyObject_DelAttrString;

            internal delegate NewReference Delegate_PyObject_GetItem(BorrowedReference op, BorrowedReference key);
            internal static Delegate_PyObject_GetItem PyObject_GetItem;
            internal delegate int Delegate_PyObject_SetItem(BorrowedReference op, BorrowedReference key, BorrowedReference value);
            internal static Delegate_PyObject_SetItem PyObject_SetItem;
            internal delegate int Delegate_PyObject_DelItem(BorrowedReference op, BorrowedReference key);
            internal static Delegate_PyObject_DelItem PyObject_DelItem;

            internal delegate nint Delegate_PyObject_Length(BorrowedReference op);
            internal static Delegate_PyObject_Length PyObject_Length;
            internal delegate NewReference Delegate_PyObject_GetIter(BorrowedReference op);
            internal static Delegate_PyObject_GetIter PyObject_GetIter;

            internal delegate int Delegate_PyMapping_HasKey(BorrowedReference op, BorrowedReference key);
            internal static Delegate_PyMapping_HasKey PyMapping_HasKey;
            

            // ==========
            internal delegate NewReference Delegate_PyDict_New();
            internal static Delegate_PyDict_New PyDict_New;
            internal delegate BorrowedReference Delegate_PyDict_GetItemString(BorrowedReference op, string key);
            internal static Delegate_PyDict_GetItemString PyDict_GetItemString;
            internal delegate int Delegate_PyDict_SetItemString(BorrowedReference pointer, string key, BorrowedReference val);
            internal static Delegate_PyDict_SetItemString PyDict_SetItemString;
            internal delegate NewReference Delegate_PyDict_Items(BorrowedReference op);
            internal static Delegate_PyDict_Items PyDict_Items;
            internal delegate NewReference Delegate_PyDict_Keys(BorrowedReference op);
            internal static Delegate_PyDict_Keys PyDict_Keys;
            internal delegate NewReference Delegate_PyDict_Values(BorrowedReference op);
            internal static Delegate_PyDict_Values PyDict_Values;
            internal delegate int Delegate_PyDict_Update(BorrowedReference a, BorrowedReference b);
            internal static Delegate_PyDict_Update PyDict_Update;
            internal delegate void Delegate_PyDict_Clear(BorrowedReference pointer);
            internal static Delegate_PyDict_Clear PyDict_Clear;
            internal delegate nint Delegate_PyDict_Size(BorrowedReference pointer);
            internal static Delegate_PyDict_Size PyDict_Size;

            internal delegate NewReference Delegate_PyList_New(nint len);
            internal static Delegate_PyList_New PyList_New;
            internal delegate NewReference Delegate_PyList_GetItem(BorrowedReference list, nint index);
            internal static Delegate_PyList_GetItem PyList_GetItem;
            internal delegate int Delegate_PyList_SetItem(BorrowedReference list, nint index, BorrowedReference item);
            internal static Delegate_PyList_SetItem PyList_SetItem;
            internal delegate int Delegate_PyList_Append(BorrowedReference list, BorrowedReference item);
            internal static Delegate_PyList_Append PyList_Append;
            internal delegate int Delegate_PyList_Insert(BorrowedReference list, nint index, BorrowedReference item);
            internal static Delegate_PyList_Insert PyList_Insert;
            internal delegate int Delegate_PyList_Reverse(BorrowedReference list);
            internal static Delegate_PyList_Reverse PyList_Reverse;
            internal delegate int Delegate_PyList_Sort(BorrowedReference list);
            internal static Delegate_PyList_Sort PyList_Sort;

            internal delegate NewReference Delegate_PyTuple_New(nint len);
            internal static Delegate_PyTuple_New PyTuple_New;
            internal delegate int Delegate_PyTuple_SetItem(BorrowedReference p, nint index, StrongReference value);
            internal static Delegate_PyTuple_SetItem PyTuple_SetItem;


            // ==========
            internal delegate int Delegate_PyIter_Check(BorrowedReference op);
            internal static Delegate_PyIter_Check PyIter_Check;
            internal delegate NewReference Delegate_PyIter_Next(BorrowedReference op);
            internal static Delegate_PyIter_Next PyIter_Next;


            internal delegate int Delegate_PySequence_Contains(BorrowedReference op, BorrowedReference value);
            internal static Delegate_PySequence_Contains PySequence_Contains;
            internal delegate nint Delegate_PySequence_Index(BorrowedReference op, BorrowedReference value);
            internal static Delegate_PySequence_Index PySequence_Index;




            // ==========
            internal delegate BorrowedReference Delegate_PyEval_GetBuiltins();
            internal static Delegate_PyEval_GetBuiltins PyEval_GetBuiltins;

            

            // ==========
            internal delegate IntPtr Delegate_PyUnicode_AsUTF8(BorrowedReference unicode);
            internal static Delegate_PyUnicode_AsUTF8 PyUnicode_AsUTF8;

            internal delegate NewReference Delegate_PyUnicode_FromString(StrPtr str);
            internal static Delegate_PyUnicode_FromString PyUnicode_FromString;

            internal delegate IntPtr Delegate_PyUnicode_AsUTF8String(BorrowedReference unicode);
            internal static Delegate_PyUnicode_AsUTF8String PyUnicode_AsUTF8String;
            
            internal delegate IntPtr Delegate_PyUnicode_AsUTF16String(BorrowedReference unicode);
            internal static Delegate_PyUnicode_AsUTF16String PyUnicode_AsUTF16String;

            internal delegate nint Delegate_PyBytes_Size(BorrowedReference op);
            internal static Delegate_PyBytes_Size PyBytes_Size;

            internal delegate IntPtr Delegate_PyBytes_AsString(BorrowedReference op);
            internal static Delegate_PyBytes_AsString PyBytes_AsString;

            internal delegate IntPtr Delegate_PyString_AsString(BorrowedReference op);
            internal static Delegate_PyString_AsString PyString_AsString;

            internal delegate NewReference Delegate_PyString_FromString(StrPtr str);
            internal static Delegate_PyString_FromString PyString_FromString;


            // ==========
            #region 数值
            internal delegate NewReference Delegate_PyLong_FromLongLong(long value);
            internal static Delegate_PyLong_FromLongLong PyLong_FromLongLong;
            internal delegate nuint Delegate_PyLong_AsSize_t(BorrowedReference value);
            internal static Delegate_PyLong_AsSize_t PyLong_AsSize_t;
            internal delegate nint Delegate_PyLong_AsSsize_t(BorrowedReference value);
            internal static Delegate_PyLong_AsSsize_t PyLong_AsSsize_t;

            internal delegate NewReference Delegate_PyLong_FromUnsignedLongLong(ulong value);
            internal static Delegate_PyLong_FromUnsignedLongLong PyLong_FromUnsignedLongLong;
            internal delegate NewReference Delegate_PyLong_FromString(StrPtr str, IntPtr pend, int thebase);
            internal static Delegate_PyLong_FromString PyLong_FromString;

            internal delegate long Delegate_PyLong_AsLongLong(BorrowedReference value);
            internal static Delegate_PyLong_AsLongLong PyLong_AsLongLong;
            internal delegate ulong Delegate_PyLong_AsUnsignedLongLong(BorrowedReference value);
            internal static Delegate_PyLong_AsUnsignedLongLong PyLong_AsUnsignedLongLong;


            internal delegate NewReference Delegate_PyFloat_FromDouble(double value);
            internal static Delegate_PyFloat_FromDouble PyFloat_FromDouble;
            internal delegate NewReference Delegate_PyFloat_FromString(BorrowedReference value);
            internal static Delegate_PyFloat_FromString PyFloat_FromString;
            internal delegate double Delegate_PyFloat_AsDouble(BorrowedReference pyfloat);
            internal static Delegate_PyFloat_AsDouble PyFloat_AsDouble;
            #endregion

            #region 数值运算
            internal delegate NewReference Delegate_PyNumber_Add(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Add PyNumber_Add;
            internal delegate NewReference Delegate_PyNumber_Subtract(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Subtract PyNumber_Subtract;
            internal delegate NewReference Delegate_PyNumber_Multiply(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Multiply PyNumber_Multiply;
            internal delegate NewReference Delegate_PyNumber_TrueDivide(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_TrueDivide PyNumber_TrueDivide;

            internal delegate NewReference Delegate_PyNumber_And(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_And PyNumber_And;
            internal delegate NewReference Delegate_PyNumber_Xor(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Xor PyNumber_Xor;
            internal delegate NewReference Delegate_PyNumber_Or(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Or PyNumber_Or;

            internal delegate NewReference Delegate_PyNumber_Lshift(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Lshift PyNumber_Lshift;
            internal delegate NewReference Delegate_PyNumber_Rshift(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Rshift PyNumber_Rshift;

            internal delegate NewReference Delegate_PyNumber_Power(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Power PyNumber_Power;
            internal delegate NewReference Delegate_PyNumber_Remainder(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_Remainder PyNumber_Remainder;


            internal delegate NewReference Delegate_PyNumber_InPlaceAdd(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceAdd PyNumber_InPlaceAdd;
            internal delegate NewReference Delegate_PyNumber_InPlaceSubtract(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceSubtract PyNumber_InPlaceSubtract;
            internal delegate NewReference Delegate_PyNumber_InPlaceMultiply(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceMultiply PyNumber_InPlaceMultiply;
            internal delegate NewReference Delegate_PyNumber_InPlaceTrueDivide(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceTrueDivide PyNumber_InPlaceTrueDivide;

            internal delegate NewReference Delegate_PyNumber_InPlaceAnd(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceAnd PyNumber_InPlaceAnd;
            internal delegate NewReference Delegate_PyNumber_InPlaceXor(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceXor PyNumber_InPlaceXor;
            internal delegate NewReference Delegate_PyNumber_InPlaceOr(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceOr PyNumber_InPlaceOr;

            internal delegate NewReference Delegate_PyNumber_InPlaceLshift(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceLshift PyNumber_InPlaceLshift;
            internal delegate NewReference Delegate_PyNumber_InPlaceRshift(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceRshift PyNumber_InPlaceRshift;

            internal delegate NewReference Delegate_PyNumber_InPlacePower(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlacePower PyNumber_InPlacePower;
            internal delegate NewReference Delegate_PyNumber_InPlaceRemainder(BorrowedReference o1, BorrowedReference o2);
            internal static Delegate_PyNumber_InPlaceRemainder PyNumber_InPlaceRemainder;

            internal delegate NewReference Delegate_PyNumber_Negative(BorrowedReference o1);
            internal static Delegate_PyNumber_Negative PyNumber_Negative;
            internal delegate NewReference Delegate_PyNumber_Positive(BorrowedReference o1);
            internal static Delegate_PyNumber_Positive PyNumber_Positive;
            internal delegate NewReference Delegate_PyNumber_Invert(BorrowedReference o1);
            internal static Delegate_PyNumber_Invert PyNumber_Invert;
            #endregion

            // ==========
            internal delegate NewReference Delegate_PyUnicode_AsEncodedString(BorrowedReference unicode, string encoding, string errors);
            internal static Delegate_PyUnicode_AsEncodedString PyUnicode_AsEncodedString;
            internal delegate NewReference Delegate_PyUnicode_Decode(StrPtr str, nuint size, string encoding, string errors);
            internal static Delegate_PyUnicode_Decode PyUnicode_Decode;

            internal delegate NewReference Delegate_PyUnicode_AsMBCSString(BorrowedReference unicode);
            internal static Delegate_PyUnicode_AsMBCSString PyUnicode_AsMBCSString;
            internal delegate NewReference Delegate_PyUnicode_DecodeMBCS(StrPtr str, nuint size, string errors);
            internal static Delegate_PyUnicode_DecodeMBCS PyUnicode_DecodeMBCS;



            // ==========
            internal delegate void Delegate_PyErr_Clear();
            internal static Delegate_PyErr_Clear PyErr_Clear;

            internal delegate void Delegate_PyErr_Print();
            internal static Delegate_PyErr_Print PyErr_Print;

            internal delegate NewReference Delegate_PyErr_NewException(StrPtr name, BorrowedReference thebase, BorrowedReference dict);
            internal static Delegate_PyErr_NewException PyErr_NewException;

            internal delegate void Delegate_PyErr_SetString(BorrowedReference type, StrPtr message);
            internal static Delegate_PyErr_SetString PyErr_SetString;

            internal delegate BorrowedReference Delegate_PyErr_Occurred();
            internal static Delegate_PyErr_Occurred PyErr_Occurred;

            internal delegate void Delegate_PyErr_Fetch(out NewReference ptype, out NewReference pvalue, out NewReference ptraceback);
            internal static Delegate_PyErr_Fetch PyErr_Fetch;

            internal delegate void Delegate_PyErr_NormalizeException(ref NewReference type, ref NewReference val, ref NewReference tb);
            internal static Delegate_PyErr_NormalizeException PyErr_NormalizeException;

            internal delegate NewReference Delegate_PyException_GetTraceback(BorrowedReference ex);
            internal static Delegate_PyException_GetTraceback PyException_GetTraceback;

            // ==========
            internal delegate void Delegate_PySys_WriteStdout(StrPtr format);
            internal static Delegate_PySys_WriteStdout PySys_WriteStdout;


            /*
            //public const string _PythonDll = @"C:\Program Files\MAXON\CINEMA 4D R13\resource\modules\python\res\Python.win64.framework\python26.dll";
            //const string _PythonDll = @"C:\Program Files\Maxon Cinema 4D R21\resource\modules\python\libs\win64\python27.vs2008.framework\python27.dll";
            const string _PythonDll = @"C:\Program Files\Maxon Cinema 4D 2024\resource\modules\python\libs\win64\python311.dll";

            [DllImport(_PythonDll, CallingConvention = CallingConvention.Cdecl)]
            public static extern void Py_Initialize();

            [DllImport(_PythonDll, CallingConvention = CallingConvention.Cdecl)]
            public static extern void Py_Finalize();


            [DllImport(_PythonDll, CallingConvention = CallingConvention.Cdecl)]
            public static extern IntPtr PyGILState_Ensure();

            [DllImport(_PythonDll, CallingConvention = CallingConvention.Cdecl)]
            public static extern void PyGILState_Release(IntPtr state);


            [DllImport(_PythonDll, CallingConvention = CallingConvention.Cdecl)]
            public static extern int PyRun_SimpleString(byte[] command);

            [DllImport(_PythonDll, CallingConvention = CallingConvention.Cdecl)]
            //public static extern int PyRun_SimpleStringFlags(StrPtr command, PyCompilerFlags flags);
            //public static extern int PyRun_SimpleStringFlags(string command, PyCompilerFlags flags);
            public static extern int PyRun_SimpleStringFlags(string command, IntPtr flags);
            */

        }

    }

    /// <summary>
    /// 编码
    /// </summary>
    internal static class Encodings
    {
        public static System.Text.Encoding UTF8 = new UTF8Encoding(false, true);
        public static System.Text.Encoding UTF16 = new UnicodeEncoding(!BitConverter.IsLittleEndian, false, true);
        public static System.Text.Encoding UTF32 = new UTF32Encoding(!BitConverter.IsLittleEndian, false, true);
    }


    /// <summary>
    /// 字符串指针
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct StrPtr : IDisposable
    {
        public IntPtr Pointer { get; set; }
        unsafe byte* Bytes => (byte*)Pointer;

        public StrPtr(string value) : this(value, Encodings.UTF8) { }

        public unsafe StrPtr(string value, Encoding encoding)
        {
            // 将字符串使用指定编码转换为字节数组（不包含 '\0' 终止符）
            var Bytes = encoding.GetBytes(value);

            // 为字符串数据在非托管内存中分配空间，比实际字节数多分配 1 个字节，用于存放结尾的 '\0'（C 风格字符串终止符）
            Pointer = Marshal.AllocHGlobal(checked(Bytes.Length + 1));

            try
            {
                // 将托管字节数组内容复制到非托管内存（Pointer 指向的位置）
                Marshal.Copy(Bytes, 0, Pointer, Bytes.Length);

                // 在非托管内存的最后一个字节写入 0（即 '\0'），确保生成的字符串以 null 结尾，兼容 C/C++、Python 等原生接口
                this.Bytes[Bytes.Length] = 0;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public unsafe string? ToString(Encoding encoding)
        {
            if (encoding is null) throw new ArgumentNullException(nameof(encoding));
            if (this.Pointer == IntPtr.Zero) return null;

            //return encoding.GetString((byte*)this.Pointer, byteCount: checked((int)this.ByteCount));
            return StrPtr.PtrToString(this.Pointer, encoding.IsSingleByte);
        }

        public unsafe nuint ByteCount
        {
            get
            {
                if (this.Pointer == IntPtr.Zero) throw new NullReferenceException();

                nuint zeroIndex = 0;
                while (this.Bytes[zeroIndex] != 0)
                {
                    zeroIndex++;
                }
                return zeroIndex;
            }
        }

        public void Dispose()
        {
            if (Pointer == IntPtr.Zero) return;
            Marshal.FreeHGlobal(Pointer);
            Pointer = IntPtr.Zero;
        }

        /// <summary>
        /// 指针转字符串
        /// </summary>
        /// <param name="Ptr"></param>
        /// <returns></returns>
        public static string PtrToString(IntPtr Ptr, bool IsWChar = false)
        {
            int Length = 0;
            if (!IsWChar)
            {
                while (Marshal.ReadByte(Ptr, Length) != 0) Length++; // 按 1 个字节长度读取
            }
            else
            {
                //return Marshal.PtrToStringUni(Ptr);
                while (Marshal.ReadInt16(Ptr, Length) != 0) Length += 2; // 按 2 个字节长度读取
            }
            byte[] Bytes = new byte[Length];
            Marshal.Copy(Ptr, Bytes, 0, Bytes.Length);

            var encoding = !IsWChar ? Encodings.UTF8 : Encodings.UTF16;
            
            return encoding.GetString(Bytes);
        }


    }


}
