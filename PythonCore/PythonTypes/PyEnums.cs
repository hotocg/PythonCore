using System;
using System.Collections.Generic;
using System.Text;

namespace PythonCore
{
    internal class PyEnums
    {

    }

    /// <summary>
    /// 编译器 cf_flags
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/veryhigh.html#c.PyCompilerFlags</para>
    /// <para>REPL = Read–Eval–Print–Loop</para>
    /// </summary>
    [Flags]
    enum PyCompilerFlags
    {
        /// <summary>
        /// 源码被视为 UTF-8 编码
        /// </summary>
        PyCF_SOURCE_IS_UTF8 = 0x0100,

        /// <summary>
        /// 编译交互式代码遇到空行时，不自动结束缩进块（比如 REPL 里逐行输入）
        /// </summary>
        PyCF_DONT_IMPLY_DEDENT = 0x0200,

        /// <summary>
        /// 代码仅编译成语法树
        /// </summary>
        PyCF_ONLY_AST = 0x0400,

        /// <summary>
        /// 忽略文件头部的编码声明（# -*- coding: ... -*-）
        /// </summary>
        PyCF_IGNORE_COOKIE = 0x0800,

        /// <summary>
        /// 支持类型注释读进 AST 里（PEP 484 的 # type: ... 注释）
        /// </summary>
        PyCF_TYPE_COMMENTS = 0x1000,

        /// <summary>
        /// 允许不完整输入（PEP）
        /// </summary>
        PyCF_ALLOW_INCOMPLETE_INPUT = 0x4000,

        /// <summary>
        /// 生成经过优化的 AST
        /// </summary>
        PyCF_OPTIMIZED_AST = 0x8000 | PyCF_ONLY_AST
    }

    /// <summary>
    /// 解析代码 start
    /// <para>https://docs.python.org/zh-cn/3.13/c-api/veryhigh.html#c.Py_file_input</para>
    /// </summary>
    enum RunStartType
    {
        /// <summary>
        /// 执行单条语句
        /// <para>"print('hello')"</para>
        /// </summary>
        Py_single_input = 256,
        /// <summary>
        /// 执行多行语句
        /// <para>"def func():</para>
        /// <para>print('hello')</para>
        /// <para>func()"</para>
        /// </summary>
        Py_file_input = 257,
        /// <summary>
        /// 计算表达式
        /// <para>"1 + 2"</para>
        /// </summary>
        Py_eval_input = 258,
        /// <summary>
        /// 函数类型输入
        /// </summary>
        Py_func_type_input = 345,
    }



}
