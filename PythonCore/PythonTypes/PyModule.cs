using System;
using System.Collections.Generic;
using System.Dynamic;
using System.IO;
using System.Text;

namespace PythonCore
{
    /// <summary>
    /// 模块对象
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/module.html#module-objects</para>
    /// </summary>
    public class PyModule : PyObject
    {
        internal string Name
        {
            get
            {
                //return Runtime.PyModule_GetName(this);
                return Variables.GetItem("__name__").ToString();
            }
        }

        public PyDict Variables
        {
            get
            {
                var DictRef = Runtime.PyModule_GetDict(Ref);
                if (DictRef.IsNull) throw new NullReferenceException("未获取到模块字典");
                return new PyDict(DictRef);
            }
        }

        //internal PyModule(NewReference Reference) : base(Reference.ToBorrowRef()) { }
        internal PyModule(BorrowedReference Reference) : this(new NewReference(Reference).ToStrongRef()) { }
        internal PyModule(in StrongReference Reference) : base(Reference)
        {
            if (!IsType(PyTypeMap.PyModuleType))
            {
                throw new TypeAccessException("该对象不是模块类型");
            }
        }

        public PyModule(string Name = "") : base(Runtime.PyModule_New(Name).ToStrongRef())
        {
            SetAttr("__name__", $"PyModule_{DateTimeOffset.UtcNow.Millisecond}".ToPython());
            //if (Runtime._PythonVersion.Major < 3) Runtime.PyDict_SetItemString(Ref, "__builtins__", Runtime.PyEval_GetBuiltins());
        }

        // ==================================================
        /// <summary>
        /// 获取模块管理的字典(即 sys.modules)
        /// </summary>
        public static PyDict SysModules
        {
            get
            {
                return new PyDict(Runtime.PyImport_GetModuleDict());
            }
        }

        public PyModule ImportAs(string Name, string AsName = null)
        {
            var _Module = Import(Name);
            AsName ??= _Module.GetAttr("__name__").As<string>();
            Set(AsName, _Module);
            return _Module;
        }

        /// <summary>
        /// 从路径导入模块
        /// </summary>
        /// <param name="Name"></param>
        /// <returns></returns>
        public static PyModule Import(string Name)
        {
            var Module = Runtime.PyImport_ImportModule(Name);
            if (Module.IsNull) PyEngine.CatchException();
            return new PyModule(Module.ToStrongRef());
        }

        /// <summary>
        /// 从指定文件导入模块
        /// </summary>
        /// <param name="Name"></param>
        /// <param name="FilePath"></param>
        /// <returns></returns>
        public static PyModule ImportFromFile(string FilePath)
        {
            dynamic sys = Import("sys");
            var Name = Path.GetFileNameWithoutExtension(FilePath);

            if (PyEngine.PythonVersion.Major >= 3)
            {
                dynamic importlib_util = Import("importlib.util");

                dynamic spec = importlib_util.spec_from_file_location(Name, FilePath);
                dynamic module = importlib_util.module_from_spec(spec);
                spec.loader.exec_module(module);

                //dynamic importlib_machinery = Import("importlib.machinery");

                //dynamic loader = importlib_machinery.ExtensionFileLoader(Name, FilePath);
                //dynamic spec = importlib_util.spec_from_loader(Name, loader);
                //dynamic module = importlib_util.module_from_spec(spec);
                //loader.exec_module(module);

                sys.modules[Name] = module;
                return new PyModule(module);
            }
            else
            {
                dynamic imp = Import("imp");
                dynamic module = imp.load_dynamic(Name, FilePath);
                sys.modules[Name] = module;
                return new PyModule(module);
            }
        }

        /// <summary>
        /// 从字符串源码导入模块
        /// </summary>
        /// <param name="Name"></param>
        /// <param name="Code"></param>
        /// <param name="FileName"></param>
        /// <returns></returns>
        public static PyModule ImportFromString(string Name, string Code, string FileName = "PyCore")
        {
            var CodeObj = Runtime.Py_CompileStringFlags(new StrPtr(Code), FileName, RunStartType.Py_file_input);
            var Module = Runtime.PyImport_ExecCodeModule(Name, CodeObj.ToBorrowRef());
            if (Module.IsNull) PyEngine.CatchException();
            return new PyModule(Module.ToStrongRef());
        }


        public PyObject Get(string AttrName)
        {
            var Dict = Variables;
            if (Dict.HasKey(AttrName))
            {
                return Dict.GetItem(AttrName);
            }
            else
            {
                throw new KeyNotFoundException($"模块 {Name} 不存在属性 {AttrName}");
            }

            return null;
        }

        public void Set(string AttrName, PyObject Value)
        {
            Variables.SetItem(AttrName, Value);
        }


        #region 动态对象属性方法
        public override bool TryGetMember(GetMemberBinder binder, out object result)
        {
            using (PyEngine.GIL())
            {
                result = Get(binder.Name);
            }
            return true;
        }

        public override bool TrySetMember(SetMemberBinder binder, object value)
        {
            using (PyEngine.GIL())
            {
                Set(binder.Name, value.ToPython());
            }
            return true;
        }
        #endregion


    }

}
