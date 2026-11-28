1. EXTRACT THE "LibreHardwareMonitor.zip" FILE.
2. ADD "LibreHardwareMonitorLib.dll" & "HidSharp.dll" INTO THE SOURCE FOLDER
3. KEEP "program.cs" and "app.manifest" file in the same folder
4. ADD "NEXUS-7.ico" IN THE FOLDER
5. OPEN "COMMAND PROMPT" IN THAT FOLDER. 


RUN THE BELOW COMMAND IN COMMAND PROMPT:-

 
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:NEXUS-7.exe /win32icon:NEXUS-7.ico /win32manifest:app.manifest /lib:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Web.Extensions.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll program.cs


