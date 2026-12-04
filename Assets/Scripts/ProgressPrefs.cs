using System;
using UnityEngine;

// Production keys are unchanged. Development tests use a separate namespace.
public static class ProgressPrefs
{
    static string prefix="";
    static ProgressPrefs()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-reviewProfile");
        if(i>=0&&i+1<args.Length)prefix="review_"+args[i+1]+"_";
#endif
    }
    public static bool HasKey(string key)=>PlayerPrefs.HasKey(prefix+key);
    public static string GetString(string key,string fallback="")=>PlayerPrefs.GetString(prefix+key,fallback);
    public static int GetInt(string key,int fallback=0)=>PlayerPrefs.GetInt(prefix+key,fallback);
    public static void SetString(string key,string value)=>PlayerPrefs.SetString(prefix+key,value);
    public static void SetInt(string key,int value)=>PlayerPrefs.SetInt(prefix+key,value);
    public static void DeleteKey(string key)=>PlayerPrefs.DeleteKey(prefix+key);
    public static void Save()=>PlayerPrefs.Save();
#if UNITY_EDITOR || DEVELOPMENT_BUILD || QA_CAPTURE
    public static IDisposable TestProfile(string name)
    {var scope=new Scope(prefix);prefix="review_"+name+"_";return scope;}
    sealed class Scope:IDisposable
    {readonly string previous;public Scope(string value){previous=value;}public void Dispose(){prefix=previous;}}
#endif
}
