using System;
using System.Diagnostics;
using System.Text;
using System.IO;


namespace WeatherDesktop.Domain.Shared
{
    static class ErrorHandler
    {
        public static void Send(Exception x)
        {
            try
            {
                var sSource = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name;
                if (!EventLog.SourceExists(sSource)) { EventLog.CreateEventSource(sSource, "Application"); }
                var raw = Encoding.ASCII.GetBytes(x.ToString());
                EventLog.WriteEntry(sSource, x.Message, EventLogEntryType.Warning, 1, 1, raw);
            }
            catch (Exception ex) 
            {
                System.IO.File.AppendAllText("loggerException.log", ex.ToString() + Environment.NewLine);
                System.IO.File.AppendAllText("Log.log", x.ToString() + Environment.NewLine);
            }
        }

        public static void LogException(Exception x)
        {
            Send(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")]
        public static void AbsouluteException(Exception x)
        {
            try
            {
                var source = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name;
                if (!EventLog.SourceExists(source)) EventLog.CreateEventSource(source, "Application");
                var raw = Encoding.ASCII.GetBytes(x.ToString());
                EventLog.WriteEntry(source, x.Message, EventLogEntryType.Error, 1, 1, raw);
            }
            catch (Exception exception)
            {
                File.AppendAllText("loggerException.log", exception + Environment.NewLine);
                File.AppendAllText("Log.log", x + Environment.NewLine);
            }
        }
    }
}
