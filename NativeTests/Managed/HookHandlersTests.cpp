// The lists of script handlers behind every hook
#include "pch.h"
#include "Check.h"
#include "..\..\IVSDKDotNetWrapper\Hooks\HookHandlers.h"

using namespace IVSDKDotNet::Hooking;

public value struct TestResult
{
	TestResult(bool intercept) : InterceptCall(intercept), Value(0) { }
	TestResult(bool intercept, int value) : InterceptCall(intercept), Value(value) { }

	bool InterceptCall;
	int Value;
};
public delegate TestResult TestHook(int arg);

public ref class TestHooks abstract sealed
{
internal:
	static HookHandlerList<TestHook>^ s_hook = gcnew HookHandlerList<TestHook>("TestHook");
	static HookHandlerList<Action<String^>>^ s_event = gcnew HookHandlerList<Action<String^>>("TestEvent");

public:
	static int Calls = 0;

	static TestResult Raise(int arg)
	{
		IVSDK_RAISE_HOOK(TestHook, TestResult, s_hook, (arg))
	}
	static void RaiseEvent(String^ text)
	{
		IVSDK_RAISE_VOID_EVENT(Action<String^>, s_event, (text))
	}

	static TestResult Ignore(int arg) { Calls++; return TestResult(false, arg); }
	static TestResult AnswerOne(int arg) { Calls++; return TestResult(true, 1); }
	static TestResult AnswerTwo(int arg) { Calls++; return TestResult(true, 2); }
	static TestResult Fail(int arg) { Calls++; throw gcnew InvalidOperationException("This handler always fails."); }
	static void OnEvent(String^ text) { Calls++; }
};

static void TestAnswers()
{
	IS_FALSE(TestHooks::Raise(5).InterceptCall); // nobody listens

	TestHook^ ignore = gcnew TestHook(&TestHooks::Ignore);
	TestHook^ one = gcnew TestHook(&TestHooks::AnswerOne);
	TestHook^ two = gcnew TestHook(&TestHooks::AnswerTwo);
	TestHooks::s_hook->Add(ignore);
	TestHooks::s_hook->Add(one);
	TestHooks::s_hook->Add(two);
	TestHooks::s_hook->Add(ignore);
	TestHooks::s_hook->Add(nullptr);

	// The first one that intercepts decides, but everybody is called
	TestHooks::Calls = 0;
	ARE_EQUAL(1, TestHooks::Raise(5).Value);
	ARE_EQUAL(4, TestHooks::Calls);

	TestHooks::s_hook->Remove(one);
	ARE_EQUAL(2, TestHooks::Raise(5).Value);

	// Only the last subscription goes, like for a normal event
	TestHooks::s_hook->Remove(ignore);
	ARE_EQUAL(2, TestHooks::s_hook->Get()->Length);

	TestHooks::s_hook->Remove(ignore);
	TestHooks::s_hook->Remove(two);
	TestHooks::s_hook->Remove(two); // is not there anymore
	ARE_EQUAL(0, TestHooks::s_hook->Get()->Length);
}

static void TestFaults()
{
	TestHooks::s_hook->Add(gcnew TestHook(&TestHooks::Fail));
	TestHooks::s_hook->Add(gcnew TestHook(&TestHooks::AnswerTwo));
	Logger::Messages->Clear();

	for (int i = 0; i < 49; i++)
		ARE_EQUAL(2, TestHooks::Raise(0).Value); // the other handler still answers

	ARE_EQUAL(3, Logger::Messages->Count); // only the first ones are logged
	ARE_EQUAL(2, TestHooks::s_hook->Get()->Length);

	TestHooks::Raise(0);
	ARE_EQUAL(1, TestHooks::s_hook->Get()->Length); // removed after 50
	ARE_EQUAL(4, Logger::Messages->Count);
}

static void TestHandlersOfAScript()
{
	System::Reflection::Assembly^ script = TestHooks::typeid->Assembly;

	// This one stands for a handler of another script: it is defined in another assembly
	TestHooks::s_event->Add(gcnew Action<String^>(&System::Diagnostics::Debug::WriteLine));
	TestHooks::s_event->Add(gcnew Action<String^>(&TestHooks::OnEvent));

	TestHooks::Calls = 0;
	TestHooks::RaiseEvent("text");
	ARE_EQUAL(1, TestHooks::Calls);

	ARE_EQUAL(0, HookHandlerListBase::RemoveAllHandlersOf(nullptr));
	ARE_EQUAL(2, HookHandlerListBase::RemoveAllHandlersOf(script)); // one of each list
	ARE_EQUAL(0, TestHooks::s_hook->Get()->Length);
	ARE_EQUAL(1, TestHooks::s_event->Get()->Length);
	ARE_EQUAL(0, HookHandlerListBase::RemoveAllHandlersOf(script));
}

void RunHookHandlersTests()
{
	TestAnswers();
	TestFaults();
	TestHandlersOfAScript();
}
