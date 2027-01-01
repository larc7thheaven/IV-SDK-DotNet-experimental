#include "pch.h"
#include "NativeFunction.h"
#include <msclr/lock.h>

namespace IVSDKDotNet
{
	namespace Native
	{

		// Scripts pass what is at hand. Only the usual mix-ups are converted: a wrong type is left for Invoke to report.
		static System::Object^ ConvertArgument(System::Object^ arg, Type^ expected)
		{
			Type^ given = arg->GetType();

			if (expected == System::Int32::typeid)
			{
				// int <-> uint keeps the bits. Convert would throw for values such as -1 or a hash above int.MaxValue
				if (given == System::UInt32::typeid)
					return (int32_t)safe_cast<uint32_t>(arg);
				if (given == System::Boolean::typeid || given == System::Single::typeid)
					return Convert::ToInt32(arg);
			}
			else if (expected == System::UInt32::typeid)
			{
				if (given == System::Int32::typeid)
					return (uint32_t)safe_cast<int32_t>(arg);
				if (given == System::Single::typeid)
					return Convert::ToUInt32(arg);
			}
			else if (expected == System::Boolean::typeid && Helper::IsNumericType(given))
				return Convert::ToBoolean(arg);

			return arg;
		}

		// ======================================================================
		// ============================= Function ===============================
		// ======================================================================
		void Function::Initialize()
		{
			if (natives)
				return;

			natives = gcnew Dictionary<uint32_t, List<MethodInfo^>^>();

			// Get all the methods within Natives class
			Type^ type = Natives::typeid;
			array<MethodInfo^>^ methodsArray = type->GetMethods(BindingFlags::Public | BindingFlags::Static);

			for (int i = 0; i < methodsArray->Length; i++)
			{
				MethodInfo^ method = methodsArray[i];

				System::String^ mName = method->Name->ToUpperInvariant();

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

		void Function::WarnOnce(uint32_t hash, String^ format, String^ name, int argumentCount)
		{
			{
				msclr::lock l(reportedMismatches);
				if (reportedMismatches->ContainsKey(hash))
					return;

				reportedMismatches->Add(hash, true);
			}

			Logger::LogWarningEx("[Function] " + format, name, argumentCount);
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

				// The extra ones are dropped by the resize below
				if (args->Length > methodParamaters->Length)
					WarnOnce(hash, "The native {0} does not take {1} argument(s), the last ones are ignored.", name, args->Length);

				int convertCount = Math::Min(args->Length, methodParamaters->Length);
				for (int i = 0; i < convertCount; i++)
				{
					Object^ arg = args[i];

					// If given arg is nullptr, this could mean that this is an out parameter
					if (!arg)
						continue;

					args[i] = ConvertArgument(arg, methodParamaters[i]->ParameterType);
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

			// Old scripts may live with the default value
			WarnOnce(hash, "The native {0} was not called: it has no version with {1} argument(s).", name, args->Length);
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