### 🧰 PythonCore

```csharp
PyEngine.Initialize();
PyEngine.PyPrint("666");

using (PyEngine.GIL())
{
    var result = PyEngine.Exec("1+1");
    Console.WriteLine(result);
}
```
