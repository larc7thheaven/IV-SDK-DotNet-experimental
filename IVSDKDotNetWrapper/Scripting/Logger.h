#pragma once

public ref class Logger
{
public:
	value struct tLogItem
	{
	public:

		/// <summary>
		/// Gets the time this item was logged.
		/// </summary>
		property DateTime LogTime
		{
		public:
			DateTime get()
			{
				return m_LogTime;
			}
		}

		/// <summary>
		/// Gets the style of this item for the IV-SDK .NET Console.
		/// </summary>
		property IVSDKDotNet::Enums::eConsoleLogStyle Style
		{
		public:
			IVSDKDotNet::Enums::eConsoleLogStyle get()
			{
				return m_Style;
			}
		}

		/// <summary>
		/// Get the text of this item.
		/// </summary>
		property String^ Text
		{
		public:
			String^ get()
			{
				return m_Text;
			}
		}

		/// <summary>
		/// Gets if this item should also be in the IV-SDK .NET Console.
		/// </summary>
		property bool AddInConsole
		{
		public:
			bool get()
			{
				return m_AddInConsole;
			}
		}

		virtual String^ ToString() override
		{
			return String::Format("[{0}] {1}", LogTime, Text);
		}

	internal:
		tLogItem(DateTime logTime, IVSDKDotNet::Enums::eConsoleLogStyle style, String^ text, bool addInConsole)
		{
			m_LogTime = logTime;
			m_Style = style;
			m_Text = text;
			m_AddInConsole = addInConsole;
		}

	private:
		DateTime m_LogTime;
		IVSDKDotNet::Enums::eConsoleLogStyle m_Style;
		String^ m_Text;
		bool m_AddInConsole;
	};

public:
	/// <summary>
	/// Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console (if set) without a specific style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="alsoShowInConsole">Sets if it should also show up in the IV-SDK .NET Console.</param>
	static void Log(String^ str, bool alsoShowInConsole);
	/// <summary>
	/// Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console without a specific style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	static void Log(String^ str);
	/// <summary>
	/// Logs a formatted message to the IVSDKDotNet.log file, and in the IV-SDK .NET Console without a specific style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="args">The objects to format.</param>
	static void LogEx(String^ str, ...array<System::Object^>^ args)
	{
		Log(String::Format(str, args), true);
	}

	/// <summary>
	/// Only available in debug builds! Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console (if set) with the "Debug" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="alsoShowInConsole">Sets if it should also show up in the IV-SDK .NET Console.</param>
	static void LogDebug(String^ str, bool alsoShowInConsole);
	/// <summary>
	/// Only available in debug builds! Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console with the "Debug" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	static void LogDebug(String^ str);
	/// <summary>
	/// Only available in debug builds! Logs a formatted message to the IVSDKDotNet.log file, and in the IV-SDK .NET Console with the "Debug" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="args">The objects to format.</param>
	static void LogDebugEx(String^ str, ...array<System::Object^>^ args)
	{
		LogDebug(String::Format(str, args), true);
	}

	/// <summary>
	/// Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console (if set) with the "Warning" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="alsoShowInConsole">Sets if it should also show up in the IV-SDK .NET Console.</param>
	static void LogWarning(String^ str, bool alsoShowInConsole);
	/// <summary>
	/// Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console with the "Warning" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	static void LogWarning(String^ str);
	/// <summary>
	/// Logs a formatted message to the IVSDKDotNet.log file, and in the IV-SDK .NET Console with the "Warning" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="args">The objects to format.</param>
	static void LogWarningEx(String^ str, ...array<System::Object^>^ args)
	{
		LogWarning(String::Format(str, args), true);
	}

	/// <summary>
	/// Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console (if set) with the "Error" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="alsoShowInConsole">Sets if it should also show up in the IV-SDK .NET Console.</param>
	static void LogError(String^ str, bool alsoShowInConsole);
	/// <summary>
	/// Logs a message to the IVSDKDotNet.log file and also shows it in the IV-SDK .NET Console with the "Error" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	static void LogError(String^ str);
	/// <summary>
	/// Logs a formatted message to the IVSDKDotNet.log file, and in the IV-SDK .NET Console with the "Error" style.
	/// </summary>
	/// <param name="str">The message to log.</param>
	/// <param name="args">The objects to format.</param>
	static void LogErrorEx(String^ str, ...array<System::Object^>^ args)
	{
		LogError(String::Format(str, args), true);
	}

	static void ForceFlush();

	static void ClearLogItems();
	/// <summary>The messages of the log. Everyone gets the same list until the next message, so do not change it: make a copy for that.</summary>
	static List<tLogItem>^ GetLogItems();
	static array<String^>^ GetLogItemsAsString();

internal:
	static void Initialize(IVSDKDotNet::SettingsFile^ settings);
	static void Shutdown();

private:
	static void Log(IVSDKDotNet::Enums::eConsoleLogStyle style, String^ str, bool alsoShowInConsole);

	static bool TryCreateStream(String^ fileName);
	static void CloseStream();
	static void StopWritingToFile(IOException^ ex);
	static void AddLogItem(tLogItem item);
	static void Write(tLogItem item);
	static void WriteToFile(tLogItem item);
	static bool AreStreamsCreated()
	{
		return m_StreamWriter != nullptr;
	}

private:
	static bool m_bWasInitialized;
	literal int MaxLogItems = 5000;
	literal int MaxEarlyItems = 100;
	static List<tLogItem>^ m_LogItems;
	// Logged before Initialize, which needs the settings first: what loading those had to say. Written once the file is open.
	static List<tLogItem>^ m_EarlyItems = gcnew List<tLogItem>();
	static List<tLogItem>^ m_LogItemsSnapshot; // what GetLogItems returns, null when m_LogItems changed since
	// Scripts, tasks and the game threads log at the same time and the console reads m_LogItems: every change of
	// m_LogItems and every write to m_StreamWriter happens under this lock.
	static Object^ s_LogLock = gcnew Object();
	static StreamWriter^ m_StreamWriter;
};