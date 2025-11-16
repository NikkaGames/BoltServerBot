using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StandRiseServer
{
	public interface ILogStream
	{
		void Debug(object msg);
		void Error(object msg);
		void Exception(System.Exception ex);
	}
	public class Logger
	{
		public static ILogStream Stream { get; set; } = new Logger.ConsoleStream();
		public static void Debug(object msg)
		{
			if (Logger.LogDebug)
			{
				Logger.Stream.Debug(msg);
			}
		}
		public static void Error(object msg)
		{
			Logger.Stream.Error(msg);
		}
		public static void Exception(System.Exception ex)
		{
			Logger.Stream.Exception(ex);
		}
		public static bool LogDebug = true;
		public class ConsoleStream : ILogStream
		{
			public void Debug(object msg)
			{
				Console.WriteLine(msg);
			}
			public void Error(object msg)
			{
				Console.WriteLine(msg);
			}
			public void Exception(System.Exception ex)
			{
				Console.WriteLine(ex.ToString());
			}
		}
	}
}
