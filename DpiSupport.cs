using System;
using System.Runtime.InteropServices;
static class DpiSupport {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 public static void Enable(){try{SetProcessDPIAware();}catch{}}
}
