#include "Logger.h"
#include "pch.h"

void Logger::Log(String^ str)
{
    Log(eConsoleLogStyle::Default, str, true);
}
void Logger::Log(String^ str, bool alsoShowInConsole)
{
    Log(eConsoleLogStyle::Default, str, alsoShowInConsole);
}

void Logger::LogDebug(String^ str)
{
#if _DEBUG
    Log(eConsoleLogStyle::Debug, str, true);
#endif
}
void Logger::LogDebug(String^ str, bool alsoShowInConsole)
{
#if _DEBUG
    Log(eConsoleLogStyle::Debug, str, alsoShowInConsole);
#endif
}

void Logger::LogWarning(String^ str)
{
    Log(eConsoleLogStyle::Warning, str, true);
}
void Logger::LogWarning(String^ str, bool alsoShowInConsole)
{
    Log(eConsoleLogStyle::Warning, str, alsoShowInConsole);
}

void Logger::LogError(String^ str)
{
    Log(eConsoleLogStyle::Error, str, true);
}
void Logger::LogError(String^ str, bool alsoShowInConsole)
{
	Log(eConsoleLogStyle::Error, str, alsoShowInConsole);
}

void Logger::ForceFlush()
{
    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        if (!AreStreamsCreated())
            return;

        m_StreamWriter->Flush();
    }
    catch (IOException^ ex)
    {
        StopWritingToFile(ex);
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}

void Logger::ClearLogItems()
{
    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        if (m_LogItems)
            m_LogItems->Clear();

        m_LogItemsSnapshot = nullptr;
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}
List<Logger::tLogItem>^ Logger::GetLogItems()
{
    // A copy: other threads log while the caller goes through the list. Only made again when something was logged.
    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        if (m_LogItems == nullptr)
            return gcnew List<tLogItem>();
        if (m_LogItemsSnapshot == nullptr)
            m_LogItemsSnapshot = gcnew List<tLogItem>(m_LogItems);

        return m_LogItemsSnapshot;
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}
array<String^>^ Logger::GetLogItemsAsString()
{
    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        if (m_LogItems == nullptr)
            return Array::Empty<String^>();
        if (m_LogItems->Count == 0)
            return Array::Empty<String^>();

        array<String^>^ items = gcnew array<String^>(m_LogItems->Count);

        for (int i = 0; i < items->Length; i++)
            items[i] = m_LogItems[i].ToString();

        return items;
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}

void Logger::Initialize(IVSDKDotNet::SettingsFile^ settings)
{
    if (m_bWasInitialized)
        return;

	m_LogItems = gcnew List<tLogItem>();

    // Get where to create the log file
    String^ logsFolderFileName = Path::Combine("IVSDKDotNet", "logs", DateTime::Now.ToString("yyyy-MM-dd HH-mm-ss") + ".log");

    // Now create the file. The one in the main directory cannot be created while another instance of the game uses it, or
    // when the directory is write protected. That must not stop IV-SDK .NET: use the logs folder then, or no file at all.
    if (!settings->GetBoolean("Main", "CreateLogFilesInMainDirectory", true) || !TryCreateStream("IVSDKDotNet.log"))
        TryCreateStream(logsFolderFileName);

    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        m_bWasInitialized = true;

        for each (tLogItem item in m_EarlyItems)
            Write(item);

        m_EarlyItems = nullptr;

        if (!AreStreamsCreated())
            AddLogItem(tLogItem(DateTime::UtcNow, eConsoleLogStyle::Warning, "The log file could not be created. Messages are only shown here.", true));
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}
void Logger::Shutdown()
{
    if (!m_bWasInitialized)
        return;

    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        m_bWasInitialized = false;

        CloseStream();

        if (m_LogItems)
        {
            m_LogItems->Clear();
            m_LogItems = nullptr;
        }

        m_LogItemsSnapshot = nullptr;
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}

bool Logger::TryCreateStream(String^ fileName)
{
    try
    {
        String^ dirName = Path::GetDirectoryName(fileName);

        if (!String::IsNullOrWhiteSpace(dirName) && !Directory::Exists(dirName))
            Directory::CreateDirectory(dirName);

        m_StreamWriter = File::CreateText(fileName);
        return true;
    }
    catch (IOException^)
    {
        return false;
    }
    catch (UnauthorizedAccessException^)
    {
        return false;
    }
}
void Logger::CloseStream()
{
    if (!AreStreamsCreated())
        return;

    StreamWriter^ writer = m_StreamWriter;
    m_StreamWriter = nullptr;

    try
    {
        writer->Close();
    }
    catch (IOException^)
    {
        // Closing writes the rest of the buffer, which fails on a full disk. There is nowhere left to report it.
    }
}
// Logging also happens inside of catch blocks, so a full disk or a removed drive must not throw out of here
void Logger::StopWritingToFile(IOException^ ex)
{
    CloseStream();
    AddLogItem(tLogItem(DateTime::UtcNow, eConsoleLogStyle::Warning, "The log file could not be written. Further messages are only shown here. " + ex->Message, true));
}

void Logger::Log(eConsoleLogStyle style, String^ str, bool alsoShowInConsole)
{
    if (str == nullptr)
        return;

    String^ fixedStr = str;

    if (!String::IsNullOrWhiteSpace(str))
    {
        // Check for unsupported characters
        if (fixedStr->Contains("{"))
            fixedStr = fixedStr->Replace("{", "");
        if (fixedStr->Contains("}"))
            fixedStr = fixedStr->Replace("}", "");
    }

    tLogItem item = tLogItem(DateTime::UtcNow, style, fixedStr, alsoShowInConsole);

    System::Threading::Monitor::Enter(s_LogLock);
    try
    {
        if (m_bWasInitialized)
            Write(item);
        else if (m_EarlyItems != nullptr && m_EarlyItems->Count < MaxEarlyItems) // null after Shutdown
            m_EarlyItems->Add(item);
    }
    finally
    {
        System::Threading::Monitor::Exit(s_LogLock);
    }
}

// Only call these while holding s_LogLock
void Logger::AddLogItem(tLogItem item)
{
    // The console only needs the latest lines. A script that logs every frame would fill the game's memory otherwise.
    if (m_LogItems->Count >= MaxLogItems)
        m_LogItems->RemoveRange(0, MaxLogItems / 5);

    m_LogItems->Add(item);
    m_LogItemsSnapshot = nullptr;
}
void Logger::Write(tLogItem item)
{
    AddLogItem(item);

    if (!AreStreamsCreated())
        return;

    try
    {
        WriteToFile(item);
    }
    catch (IOException^ ex)
    {
        StopWritingToFile(ex);
    }
}
void Logger::WriteToFile(tLogItem item)
{
    m_StreamWriter->WriteLine(item.ToString());

    // The writer is buffered: without this the last lines before a crash (the interesting ones) never reached
    // IVSDKDotNet.log. Warnings and errors are rare, normal lines stay buffered.
    if (item.Style == eConsoleLogStyle::Warning || item.Style == eConsoleLogStyle::Error)
        m_StreamWriter->Flush();
}
