using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PythonCore
{
    //public class PyDict : PyIterable, IDictionary<PyObject, PyObject>
    public class PyDict : PyIterable
    {
        internal PyDict(BorrowedReference Reference) : base(Reference) { }
        internal PyDict(in StrongReference Reference) : base(Reference) { }

        public PyDict() : base(Runtime.PyDict_New().ToBorrowRef())
        {
            // Python 3 以下，新建的字典没有内建模块 __builtins__，会导致 Python 解释器无法执行最基本的内建函数（print、range、len、...）
            if (Runtime._PythonVersion.Major < 3) Runtime.PyDict_SetItemString(Ref, "__builtins__", Runtime.PyEval_GetBuiltins());
        }

        public PyDict(PyObject obj) : base(obj.IsNull ? BorrowedReference.Null : obj.Ref)
        {
            
        }

        public PyDict(object obj)
        {
            Pointer = Runtime.PyDict_New().Pointer;

            Type ObjType = obj.GetType();
            foreach (var prop in ObjType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var key = prop.Name;
                var val = prop.GetValue(obj);
                SetItem(key, val.ToPython());
            }
        }

        public PyDict (IDictionary dict)
        {
            Pointer = Runtime.PyDict_New().Pointer;
            foreach (DictionaryEntry kv in dict)
            {
                SetItem(kv.Key.ToPython(), kv.Value.ToPython());
            }
        }

        public virtual bool HasKey(PyObject Key)
        {
            return Runtime.PyMapping_HasKey(this, Key);
        }
        public virtual bool HasKey(string Key)
        {
            var KeyObj = new PyString(Key);
            return HasKey(KeyObj);
        }


        public PyIterable Items()
        {
            return new PyIterable(Runtime.PyDict_Items(this).ToStrongRef());
        }
        public PyIterable Keys()
        {
            return new PyIterable(Runtime.PyDict_Keys(this).ToStrongRef());
        }
        public PyIterable Values()
        {
            return new PyIterable(Runtime.PyDict_Values(this).ToStrongRef());
        }
        public bool Update(PyObject obj)
        {
            return Runtime.PyDict_Update(this, obj);
        }
        public void Clear()
        {
            Runtime.PyDict_Clear(this);
        }


        public static bool IsDictType(PyObject obj)
        {
            return obj.IsType(PyTypeMap.PyDictType);
        }


        // =====
        /*
        public object this[PyObject key]
        {
            get
            {
                //using var pyKey = key.ToPython();
                //using var val = Runtime.PyDict_GetItem(this, pyKey);
                //return val.ToManaged();
                return GetItem(key);
            }
            set
            {
                //using var pyKey = key.ToPython();
                //Runtime.PyDict_SetItem(this, pyKey, value.ToPython());
                SetItem(key, value.ToPython());
            }
        }

        //    public ICollection<object> Keys
        //    {
        //        return new PyIterable(Runtime.PyDict_Keys(this).ToStrongRef()).Select(x => (object) x).ToList();
        //        //return new PyIterable(Runtime.PyDict_Keys(this).ToStrongRef());
        //    }
        //    public ICollection<object> Values
        //    {
        //        return new PyIterable(Runtime.PyDict_Values(this).ToStrongRef()).Select(x => (object) x).ToList();
        //    //return new PyIterable(Runtime.PyDict_Values(this).ToStrongRef());
        //}
        public ICollection<PyObject> Keys => new PyIterable(Runtime.PyDict_Keys(this).ToStrongRef()).ToList();
        //public ICollection<PyObject> Keys => Items().ToList();
        public ICollection<PyObject> Values => new PyIterable(Runtime.PyDict_Values(this).ToStrongRef()).ToList();
        public int Count => (int)Runtime.PyDict_Size(this);
        public bool IsReadOnly => false;

        public void Add(PyObject key, PyObject value) => this[key] = value;
        public bool ContainsKey(PyObject key) => HasKey(key.ToPython());
        public bool Remove(PyObject key)
        {
            //using var pyKey = key.ToPython();
            //return Runtime.PyDict_DelItem(this, pyKey);
            return true;
        }
        public bool TryGetValue(PyObject key, out PyObject value)
        {
            if (ContainsKey(key))
            {
                //value = this[key];
                value = GetItem(key);
                return true;
            }
            value = null;
            return false;
        }

        public void Add(KeyValuePair<PyObject, PyObject> item) => Add(item.Key, item.Value);
        //public void Clear() => Runtime.PyDict_Clear(this);
        public bool Contains(KeyValuePair<PyObject, PyObject> item)
        {
            if (TryGetValue(item.Key, out var val))
                return Equals(val, item.Value);
            return false;
        }
        public void CopyTo(KeyValuePair<PyObject, PyObject>[] array, int arrayIndex) => throw new NotImplementedException();
        public bool Remove(KeyValuePair<PyObject, PyObject> item) => Remove(item.Key);
        public IEnumerator<KeyValuePair<PyObject, PyObject>> GetEnumerator()
        {
            foreach (var keyObj in Keys)
            {
                var key = keyObj;
                var val = GetItem(key);
                yield return new KeyValuePair<PyObject, PyObject>(key, val);
            }

            //foreach (var item in Keys)
            //{
            //    var key = item[0];
            //    var val = item[1];
            //    var a = new KeyValuePair<PyObject, PyObject>(key, val);
            //    yield return a;
            //}
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        */
    }

    /// <summary>
    /// 关键字参数
    /// </summary>
    public class PyKeywordArgs : PyDict
    {
        public PyKeywordArgs() : base() { }
    }



}
