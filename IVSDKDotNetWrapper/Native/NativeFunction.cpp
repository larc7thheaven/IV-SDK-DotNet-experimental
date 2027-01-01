#include "pch.h"
#include "NativeFunction.h"

namespace IVSDKDotNet
{
	namespace Native
	{

		// ======================================================================
		// ============================= Function ===============================
		// ======================================================================
		void Function::Init()
		{
			if (natives)
				return;

			natives = gcnew Dictionary<uint32_t, List<MethodInfo^>^>();

			// Get all the methods within Natives class
			Type^ type = Natives::typeid;
			array<MethodInfo^>^ methodsArray = type->GetMethods(BindingFlags::Public | BindingFlags::Static);

			// Populate dict
			for (int i = 0; i < methodsArray->Length; i++)
			{
				MethodInfo^ method = methodsArray[i];

				if (!method)
					continue;

				System::String^ mName = method->Name->ToUpperInvariant(); // was ->ToLower() before

				if (mName->StartsWith("_", System::StringComparison::Ordinal))
					mName = mName->Remove(0, 1);

				// Generate unique hash for this native for faster lookups
				uint32_t hash = RAGE::AtStringHash(mName);

				if (natives->ContainsKey(hash))
				{
					// Native with this hash was already added, must be an overload method
					natives[hash]->Add(method);
				}
				else
				{
					List<MethodInfo^>^ list = gcnew List<MethodInfo^>();
					list->Add(method);
					natives->Add(hash, list);
				}
			}
		}

		uint32_t Function::GetHashOfName(String^ name)
		{
			return RAGE::AtStringHash(name->ToUpperInvariant()->Trim());
		}
		// A native with one version is always used: missing arguments are out parameters, and extra ones are dropped
		MethodInfo^ Function::FindMethod(uint32_t hash, int argumentCount)
		{
			List<MethodInfo^>^ methods = natives[hash];
			if (methods->Count == 1)
				return methods[0];

			for each (MethodInfo^ method in methods)
			{
				if (method->GetParameters()->Length == argumentCount)
					return method;
			}

			return nullptr;
		}

		bool Function::CanCall(String^ name, int argumentCount)
		{
			if (String::IsNullOrWhiteSpace(name))
				return false;

			uint32_t hash = GetHashOfName(name);
			return natives->ContainsKey(hash) && FindMethod(hash, argumentCount);
		}

		generic <typename T>
		T Function::Call(String^ name, ...array<Object^>^ args)
		{
			if (String::IsNullOrWhiteSpace(name))
				throw gcnew ArgumentException("The name of the native function is missing.", "name");
			if (!args) // Call(name, null)
				args = gcnew array<Object^>(1);

			uint32_t hash = GetHashOfName(name);

			// Check if native method exists
			if (!natives->ContainsKey(hash))
			{
				throw gcnew IVSDKDotNet::Exceptions::NativeNotFoundException(name);
			}

			MethodInfo^ foundMethod = FindMethod(hash, args->Length);

			// Invoke found method
			if (foundMethod)
			{
				// Convert given argument types to expected function types
				array<ParameterInfo^>^ methodParamaters = foundMethod->GetParameters();

				// More arguments than the native has: the extra ones are dropped by the resize below
				int convertCount = Math::Min(args->Length, methodParamaters->Length);
				for (int i = 0; i < convertCount; i++)
				{
					Object^ arg = args[i];

					// If given arg is nullptr, this could mean that this is an out parameter
					if (!arg)
						continue;

					ParameterInfo^ methodParamInfo = methodParamaters[i];

					Type^ argType = arg->GetType();

					// Convert arg to Int32 (int)
					if (methodParamInfo->ParameterType == System::Int32::typeid
						&& argType == System::Boolean::typeid)
						args[i] = Convert::ToInt32(arg);

					// int <-> uint keeps the bits. Convert would throw for values such as -1 or a hash above int.MaxValue
					if (methodParamInfo->ParameterType == System::Int32::typeid && argType == System::UInt32::typeid)
						args[i] = (int32_t)safe_cast<uint32_t>(arg);

					// Convert arg from float to Int32 (int)
					if (methodParamInfo->ParameterType == System::Int32::typeid
						&& argType == System::Single::typeid)
						args[i] = Convert::ToInt32(arg);

					// Convert arg from float to UInt32 (uint)
					if (methodParamInfo->ParameterType == System::UInt32::typeid
						&& argType == System::Single::typeid)
						args[i] = Convert::ToUInt32(arg);

					// Convert arg to UInt32 (uint)
					if (methodParamInfo->ParameterType == System::UInt32::typeid && argType == System::Int32::typeid)
						args[i] = (uint32_t)safe_cast<int32_t>(arg);

					// Convert arg to Boolean (bool)
					if (methodParamInfo->ParameterType == System::Boolean::typeid && Helper::IsNumericType(argType))
						args[i] = Convert::ToBoolean(arg);
				}

				// Resize array to the expected parameter count
				if (args->Length != methodParamaters->Length)
				{
					Array::Resize(args, methodParamaters->Length);
				}

				// null for natives that return nothing, which cannot be cast to a value type such as int
				Object^ n = foundMethod->Invoke(nullptr, args);
				return n ? (T)n : T();
			}

			// Old scripts may live with the default value, so this is only reported, once for each native
			System::Threading::Monitor::Enter(reportedMismatches);
			try
			{
				if (!reportedMismatches->ContainsKey(hash))
				{
					reportedMismatches->Add(hash, true);
					Logger::LogWarningEx("[Function] The native {0} was not called: it has no version with {1} argument(s).", name, args->Length);
				}
			}
			finally
			{
				System::Threading::Monitor::Exit(reportedMismatches);
			}

			return T();
		}
		void Function::Call(String^ name, ...array<Object^>^ args)
		{
			Call<Object^>(name, args);
		}


		// ======================================================================
		// ============================ FunctionV2 ==============================
		// ======================================================================
		generic <typename T>
		T FunctionV2::Call(uint32_t hash, ...array<NativeArg>^ args)
		{
			return GetManagerScript()->CallNativeUsingManagedNativeCaller<T>(hash, args);
		}
		void FunctionV2::Call(uint32_t hash, ...array<NativeArg>^ args)
		{
			Call<uint32_t>(hash, args);
		}

		generic <typename T>
		T FunctionV2::Call(eNativeHash hash, ...array<NativeArg>^ args)
		{
			return Call<T>((uint32_t)hash, args);
		}
		void FunctionV2::Call(eNativeHash hash, ...array<NativeArg>^ args)
		{
			Call<uint32_t>((uint32_t)hash, args);
		}

	}
}