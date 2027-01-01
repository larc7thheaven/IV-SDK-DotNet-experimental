#include "pch.h"
#include "Native.h"
#include "Scripts.h"

using namespace IVSDKDotNet::Manager;

namespace IVSDKDotNet
{
	namespace Manager
	{

		// ======================================================================
		// ========================== ManagerScript =============================
		// ======================================================================
		ManagerScript::ManagerScript()
		{
		}

		// ======================================================================
		// ========================== ManagerPlugin =============================
		// ======================================================================
		ManagerPlugin::ManagerPlugin(String^ displayName, String^ author)
		{
			ID = Guid::NewGuid();
			DisplayName = displayName;
			Author = author;
		}

	}

	// =========================================================================
	// ================================== Script ===============================
	// =========================================================================
	Script::Script(bool internalCtor, Guid id)
	{
		m_bInternalCtorWasUsed = internalCtor;
		ID = id;
	}
	Script::Script(Guid id, bool useThreadedTick)
	{
		ScriptDomain = AppDomain::CurrentDomain;
		ID = id;
		m_bUseThreadedTick = useThreadedTick;
	}
	Script::Script(Guid id)
	{
		ScriptDomain = AppDomain::CurrentDomain;
		ID = id;
	}
	Script::Script()
	{
		ScriptDomain = AppDomain::CurrentDomain;
		ID = Guid::NewGuid();
	}

	Guid Script::StartNewTask(Func<Object^>^ funcToExecute)
	{
		MANAGER_CHECK_WITH_RETURN(Guid::Empty);
		return GetManagerScript()->StartNewTask(this->ID, funcToExecute, nullptr);
	}
	Guid Script::StartNewTask(Func<Object^>^ funcToExecute, Action<Object^>^ continueWithAction)
	{
		MANAGER_CHECK_WITH_RETURN(Guid::Empty);
		return GetManagerScript()->StartNewTask(this->ID, funcToExecute, continueWithAction);
	}

	Guid Script::StartNewTimer(int interval, Action^ actionToExecute)
	{
		MANAGER_CHECK_WITH_RETURN(Guid::Empty);
		return GetManagerScript()->StartNewTimer(this->ID, interval, actionToExecute);
	}

	void Script::WaitInTask(Guid id, int waitTimeInMilliseconds)
	{
		MANAGER_CHECK();
		GetManagerScript()->WaitInTask(id, waitTimeInMilliseconds);
	}

	void Script::AbortTaskOrTimer(Guid id)
	{
		MANAGER_CHECK();
		GetManagerScript()->AbortTaskOrTimer(id);
	}
	void Script::ChangeTimerState(Guid id, bool pause)
	{
		MANAGER_CHECK();
		GetManagerScript()->ChangeTimerState(id, pause);
	}
	void Script::ChangeTimerInterval(Guid id, int interval)
	{
		MANAGER_CHECK();
		GetManagerScript()->ChangeTimerInterval(id, interval);
	}

	void Script::ShowSubtitleMessage(String^ str, uint32_t time)
	{
		IVSDKDotNet::Native::Natives::PRINT_STRING_WITH_LITERAL_STRING_NOW("STRING", str, time, true);
	}
	void Script::ShowSubtitleMessage(String^ str, int time)
	{
		ShowSubtitleMessage(str, (uint32_t)Math::Max(time, 0));
	}
	void Script::ShowSubtitleMessageEx(String^ str, ...array<System::Object^>^ args)
	{
		ShowSubtitleMessage(String::Format(str, args), 3000u);
	}
	void Script::ShowSubtitleMessage(String^ str, ...array<System::Object^>^ args)
	{
		ShowSubtitleMessageEx(str, args);
	}
	void Script::ShowSubtitleMessage(String^ str)
	{
		ShowSubtitleMessage(str, 2000u);
	}

	bool Script::IsKeyPressed(Keys key)
	{
		return Helper::IsKeyPressed(key);
	}
	bool Script::Abort()
	{
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->AbortScript(ID);
	}

	bool Script::RegisterConsoleCommand(String^ name, Action<array<String^>^>^ actionToExecute)
	{
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->RegisterConsoleCommand(ID, name, actionToExecute);
	}

	bool Script::RegisterPhoneNumber(String^ number, Action^ dialingAction)
	{
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->RegisterPhoneNumber(ID, number, dialingAction);
	}
	bool Script::UnregisterPhoneNumber(String^ number)
	{
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->UnregisterPhoneNumber(ID, number);
	}

	String^ Script::GetName()
	{
		MANAGER_CHECK_WITH_RETURN(String::Empty);
		return GetManagerScript()->GetScriptName(this->ID);
	}
	String^ Script::GetFullPath()
	{
		MANAGER_CHECK_WITH_RETURN(String::Empty);
		return GetManagerScript()->GetScriptFullPath(this->ID);
	}

	bool Script::DoesScriptExist(Guid id)
	{
		return GetScript(id) != nullptr;
	}
	bool Script::DoesScriptExist(String^ name)
	{
		return GetScript(name) != nullptr;
	}

	bool Script::IsScriptRunning(Guid id)
	{
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->IsScriptRunning(id);
	}
	bool Script::IsScriptRunning(String^ name)
	{
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->IsScriptRunning(name);
	}

	Script^ Script::GetScript(Guid id)
	{
		MANAGER_CHECK_WITH_RETURN(nullptr);
		return GetManagerScript()->GetScript(id);
	}
	Script^ Script::GetScript(String^ name)
	{
		MANAGER_CHECK_WITH_RETURN(nullptr);
		return GetManagerScript()->GetScript(name);
	}

	int Script::GetActiveScriptCount()
	{
		MANAGER_CHECK_WITH_RETURN(0);
		return GetManagerScript()->GetActiveScriptsCount();
	}

	bool Script::SendScriptCommand(Script^ toScript, String^ command, array<Object^>^ parameters, [OutAttribute] Object^% result)
	{
		result = nullptr;

		if (!toScript)
			return false;
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->SendScriptCommand(ID, toScript->ID, command, parameters, result);
	}
	bool Script::SendScriptCommand(Guid toScript, String^ command, array<Object^>^ parameters, [OutAttribute] Object^% result)
	{
		result = nullptr;

		if (toScript == Guid::Empty)
			return false;
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->SendScriptCommand(ID, toScript, command, parameters, result);
	}
	bool Script::SendScriptCommand(String^ toScript, String^ command, array<Object^>^ parameters, [OutAttribute] Object^% result)
	{
		result = nullptr;

		if (!toScript)
			return false;
		MANAGER_CHECK_WITH_RETURN(false);
		return GetManagerScript()->SendScriptCommand(ID, toScript, command, parameters, result);
	}

}