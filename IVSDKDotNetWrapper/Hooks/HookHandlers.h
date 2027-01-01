#pragma once

namespace IVSDKDotNet
{
	namespace Hooking
	{

		/// <summary>
		/// Base of all handler lists. Knows every list, so the handlers of a script that got aborted can be removed from all of them.
		/// </summary>
		ref class HookHandlerListBase abstract
		{
		internal:
			/// <summary>
			/// Removes every handler that is defined in the given script assembly from every hook.
			/// Without this a script that was aborted or reloaded would still answer the hooks (and be called) for the rest of the session.
			/// </summary>
			/// <returns>How many handlers got removed.</returns>
			static int RemoveAllHandlersOf(Assembly^ assembly)
			{
				if (assembly == nullptr)
					return 0;

				array<HookHandlerListBase^>^ lists;
				System::Threading::Monitor::Enter(s_lists);
				try { lists = s_lists->ToArray(); }
				finally { System::Threading::Monitor::Exit(s_lists); }

				int removed = 0;
				for (int i = 0; i < lists->Length; i++)
					removed += lists[i]->RemoveHandlersOf(assembly);

				return removed;
			}

		protected:
			HookHandlerListBase(String^ hookName)
			{
				m_hookName = hookName;
				m_faults = gcnew Dictionary<Delegate^, int>();

				System::Threading::Monitor::Enter(s_lists);
				try { s_lists->Add(this); }
				finally { System::Threading::Monitor::Exit(s_lists); }
			}

			virtual int RemoveHandlersOf(Assembly^ assembly) abstract;
			virtual void RemoveHandler(Delegate^ handler) abstract;

		internal:
			/// <summary>
			/// Logs an exception a handler threw. It must not reach the game function that is hooked (that would end the process).
			/// A handler that keeps throwing is removed, some hooks are called thousands of times per second.
			/// </summary>
			void ReportFault(Delegate^ handler, Exception^ ex)
			{
				int count = 0;

				System::Threading::Monitor::Enter(m_faults);
				try
				{
					m_faults->TryGetValue(handler, count);
					m_faults[handler] = ++count;
				}
				finally
				{
					System::Threading::Monitor::Exit(m_faults);
				}

				if (count <= 3)
					Logger::LogError(String::Format("[Hooks] A script handler of {0} threw an exception (occurrence {1}). The game continues as if it was not there. Details: {2}", m_hookName, count, ex));

				if (count == MaxFaultsPerHandler)
				{
					RemoveHandler(handler);

					System::Threading::Monitor::Enter(m_faults);
					try { m_faults->Remove(handler); }
					finally { System::Threading::Monitor::Exit(m_faults); }

					Logger::LogError(String::Format("[Hooks] Removed a script handler of {0} because it threw {1} exceptions. Last one: {2}", m_hookName, count, ex));
				}
			}

		protected:
			/// <summary>
			/// Drops the fault counts of an aborted script. They would keep its handlers, and everything those reference, in memory.
			/// </summary>
			void ForgetFaultsOf(Assembly^ assembly)
			{
				System::Threading::Monitor::Enter(m_faults);
				try
				{
					for each (Delegate^ handler in gcnew List<Delegate^>(m_faults->Keys))
					{
						if (assembly->Equals(handler->Method->Module->Assembly))
							m_faults->Remove(handler);
					}
				}
				finally
				{
					System::Threading::Monitor::Exit(m_faults);
				}
			}

		private:
			literal int MaxFaultsPerHandler = 50;

			static List<HookHandlerListBase^>^ s_lists = gcnew List<HookHandlerListBase^>();

			String^ m_hookName;
			Dictionary<Delegate^, int>^ m_faults;
		};

		/// <summary>
		/// The subscribers of one hook. Raising iterates the array returned by Get (replaced as a whole on every change), so it needs
		/// no lock and allocates nothing.
		/// </summary>
		template <typename TDelegate>
		ref class HookHandlerList : HookHandlerListBase
		{
		internal:
			HookHandlerList(String^ hookName) : HookHandlerListBase(hookName)
			{
				m_lock = gcnew Object();
				m_handlers = gcnew array<TDelegate^>(0);
			}

			array<TDelegate^>^ Get()
			{
				return m_handlers;
			}

			void Add(TDelegate^ handler)
			{
				if (handler == nullptr)
					return;

				System::Threading::Monitor::Enter(m_lock);
				try
				{
					List<TDelegate^>^ list = gcnew List<TDelegate^>(m_handlers);

					array<Delegate^>^ parts = handler->GetInvocationList();
					for (int i = 0; i < parts->Length; i++)
						list->Add(safe_cast<TDelegate^>(parts[i]));

					m_handlers = list->ToArray();
				}
				finally
				{
					System::Threading::Monitor::Exit(m_lock);
				}
			}
			void Remove(TDelegate^ handler)
			{
				if (handler == nullptr)
					return;

				System::Threading::Monitor::Enter(m_lock);
				try
				{
					List<TDelegate^>^ list = gcnew List<TDelegate^>(m_handlers);

					// Like a normal event: only the last subscription of a handler is removed
					array<Delegate^>^ parts = handler->GetInvocationList();
					for (int i = 0; i < parts->Length; i++)
					{
						int index = list->LastIndexOf(safe_cast<TDelegate^>(parts[i]));
						if (index >= 0)
							list->RemoveAt(index);
					}

					m_handlers = list->ToArray();
				}
				finally
				{
					System::Threading::Monitor::Exit(m_lock);
				}
			}

		protected:
			virtual int RemoveHandlersOf(Assembly^ assembly) override
			{
				ForgetFaultsOf(assembly);

				System::Threading::Monitor::Enter(m_lock);
				try
				{
					List<TDelegate^>^ list = gcnew List<TDelegate^>();
					for (int i = 0; i < m_handlers->Length; i++)
					{
						if (!assembly->Equals(m_handlers[i]->Method->Module->Assembly))
							list->Add(m_handlers[i]);
					}

					int removed = m_handlers->Length - list->Count;
					if (removed > 0)
						m_handlers = list->ToArray();

					return removed;
				}
				finally
				{
					System::Threading::Monitor::Exit(m_lock);
				}
			}
			virtual void RemoveHandler(Delegate^ handler) override
			{
				Remove(safe_cast<TDelegate^>(handler));
			}

		private:
			Object^ m_lock;
			array<TDelegate^>^ m_handlers;
		};

	}
}

// Declares a static event whose subscribers are kept in a HookHandlerList
#define IVSDK_HOOK_EVENT(delegateType, eventName, list) \
	static event delegateType^ eventName \
	{ \
		void add(delegateType^ d) { list->Add(d); } \
		void remove(delegateType^ d) { list->Remove(d); } \
	}

// Body of a raiser. Every subscriber is called, an exception of one does not stop the others. The first subscriber that
// intercepts the call decides the result, so a later one that does not care cannot undo its answer.
#define IVSDK_RAISE_HOOK(delegateType, resultType, list, args) \
	resultType result = resultType(false); \
	array<delegateType^>^ handlers = list->Get(); \
	for (int i = 0; i < handlers->Length; i++) \
	{ \
		try \
		{ \
			resultType answer = handlers[i] args; \
			if (!result.InterceptCall && answer.InterceptCall) \
				result = answer; \
		} \
		catch (Exception^ ex) \
		{ \
			list->ReportFault(handlers[i], ex); \
		} \
	} \
	return result;

// The same for events whose handlers return true to say that they handled the call
#define IVSDK_RAISE_BOOL_HOOK(delegateType, list, args) \
	bool result = false; \
	array<delegateType^>^ handlers = list->Get(); \
	for (int i = 0; i < handlers->Length; i++) \
	{ \
		try \
		{ \
			if (handlers[i] args) \
				result = true; \
		} \
		catch (Exception^ ex) \
		{ \
			list->ReportFault(handlers[i], ex); \
		} \
	} \
	return result;

// The same for events without a result
#define IVSDK_RAISE_VOID_EVENT(delegateType, list, args) \
	array<delegateType^>^ handlers = list->Get(); \
	for (int i = 0; i < handlers->Length; i++) \
	{ \
		try \
		{ \
			handlers[i] args; \
		} \
		catch (Exception^ ex) \
		{ \
			list->ReportFault(handlers[i], ex); \
		} \
	}
