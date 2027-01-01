#pragma once

namespace IVSDKDotNet
{
	namespace Native
	{
		/// <summary>
		/// This class gives you the possiblity to manually call native functions by their name.
		/// This works by using reflection to find the method by its name and then calling it.
		/// Disadvantage of this is that you can only call functions which actually exist in the Natives class.
		/// <para>A call with a wrong number of arguments logs a warning and returns the default value, while FunctionV2 throws for a wrong argument.</para>
		/// <para>New scripts should use FunctionV2. This class stays for existing scripts and for calls whose argument types are not known when the script is compiled.</para>
		/// </summary>
		public ref class Function
		{
		internal:
			static void Initialize();

		public:
			/// <summary>
			/// Calls a native function by name and returns the result the native returned.
			/// </summary>
			/// <typeparam name="T">The return type of the native.</typeparam>
			/// <param name="name">The name of the native function to call.</param>
			/// <param name="args">The arguments of the native function. Arguments the native does not have are dropped, with a warning in the log.</param>
			/// <exception cref="IVSDKDotNet::Exceptions::NativeNotFoundException">There is no native with this name.</exception>
			/// <remarks>If the native has several versions and none takes this number of arguments, nothing is called: the log gets a warning and the
			/// result is the default value. <see cref="CanCall"/> tells before the call.</remarks>
			/// <returns>The result of the called native function.</returns>
			generic <typename T>
			static T Call(String^ name, ...array<Object^>^ args);

			/// <summary>
			/// Calls a native function by name.
			/// </summary>
			/// <param name="name">The name of the native function to call.</param>
			/// <param name="args">The arguments of the native function. Arguments the native does not have are dropped, with a warning in the log.</param>
			/// <exception cref="IVSDKDotNet::Exceptions::NativeNotFoundException">There is no native with this name.</exception>
			/// <remarks>If the native has several versions and none takes this number of arguments, nothing is called: the log gets a warning and the
			/// result is the default value. <see cref="CanCall"/> tells before the call.</remarks>
			static void Call(String^ name, ...array<Object^>^ args);

			/// <summary>
			/// Checks if Call would call a native. Call itself only logs a warning when no version of the native has the given number of arguments.
			/// </summary>
			/// <param name="name">The name of the native function.</param>
			/// <param name="argumentCount">The number of arguments.</param>
			/// <returns>False if there is no native with this name, or if none of its versions has this number of arguments.</returns>
			static bool CanCall(String^ name, int argumentCount);

		private:
			static uint32_t GetHashOfName(String^ name);
			static MethodInfo^ FindMethod(uint32_t hash, int argumentCount);
			// Scripts call natives every frame, so each native gets only one warning
			static void WarnOnce(uint32_t hash, String^ format, String^ name, int argumentCount);

		private:
			static Dictionary<uint32_t, List<MethodInfo^>^>^ natives;
			static Dictionary<uint32_t, bool>^ reportedMismatches = gcnew Dictionary<uint32_t, bool>();

		};

		/// <summary>
		/// Calls native functions by their hash, without reflection. New scripts should use this one instead of Function.
		/// </summary>
		public ref class FunctionV2
		{
		public:
			/// <summary>
			/// Calls a native function by its hash.
			/// </summary>
			/// <param name="hash">The hash of the native function to call.</param>
			/// <param name="args">The arguments of the native function.</param>
			/// <exception cref="InvalidOperationException">An argument could not be passed to the native, for example because there are too many.</exception>
			/// <exception cref="NotSupportedException">The type of an argument or of the result is not supported.</exception>
			/// <typeparam name="T">The return type of the native.</typeparam>
			/// <returns>The result of the native, or the default value before the first frame of the game, when natives cannot be called yet.</returns>
			generic <typename T>
			static T Call(uint32_t hash, ...array<NativeArg>^ args);
			/// <summary>
			/// Calls a native function by its hash.
			/// </summary>
			/// <param name="hash">The hash of the native function to call.</param>
			/// <param name="args">The arguments of the native function.</param>
			/// <exception cref="InvalidOperationException">An argument could not be passed to the native, for example because there are too many.</exception>
			/// <exception cref="NotSupportedException">The type of an argument or of the result is not supported.</exception>
			static void Call(uint32_t hash, ...array<NativeArg>^ args);

			/// <summary>
			/// Calls a native function by its hash.
			/// </summary>
			/// <param name="hash">The hash of the native function to call.</param>
			/// <param name="args">The arguments of the native function.</param>
			/// <exception cref="InvalidOperationException">An argument could not be passed to the native, for example because there are too many.</exception>
			/// <exception cref="NotSupportedException">The type of an argument or of the result is not supported.</exception>
			/// <typeparam name="T">The return type of the native.</typeparam>
			/// <returns>The result of the native, or the default value before the first frame of the game, when natives cannot be called yet.</returns>
			generic <typename T>
			static T Call(eNativeHash hash, ...array<NativeArg>^ args);
			/// <summary>
			/// Calls a native function by its hash.
			/// </summary>
			/// <param name="hash">The hash of the native function to call.</param>
			/// <param name="args">The arguments of the native function.</param>
			/// <exception cref="InvalidOperationException">An argument could not be passed to the native, for example because there are too many.</exception>
			/// <exception cref="NotSupportedException">The type of an argument or of the result is not supported.</exception>
			static void Call(eNativeHash hash, ...array<NativeArg>^ args);

		};
	}
}