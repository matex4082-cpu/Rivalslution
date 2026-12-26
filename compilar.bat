set C=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /win32icon:icono.ico
%C% /out:Rivalslution.exe Rivalslution.cs Cristal.cs Actualizador.cs
%C% /out:Instalar_Rivalslution.exe /resource:Rivalslution.exe,app.exe Instalador.cs Cristal.cs
pause
