#pragma once

namespace IVSDKDotNet
{
	public ref class IVModelInfo
	{
	internal:
		literal int MaxModelInfos = 31000;

	public:
		/// <summary>
		/// A new array with every slot of the game. A slot without a model has an instance, too, whose GetUIntPtr is zero.
		/// Use <see cref="GetModelInfoFromIndex"/> for a single one.
		/// </summary>
		static property array<IVBaseModelInfo^>^ ModelInfos
		{
		public:
			array<IVBaseModelInfo^>^ get()
			{
				CBaseModelInfo** ptr = CModelInfo::ms_modelInfoPtrs;
				NULLPTR_CHECK_WITH_RETURN(ptr, nullptr);

				array<IVBaseModelInfo^>^ arr = gcnew array<IVBaseModelInfo^>(MaxModelInfos);

				for(int i = 0; i < arr->Length; i++)
					arr[i] = gcnew IVBaseModelInfo(ptr[i]);

				return arr;
			}
			void set(array<IVBaseModelInfo^>^ value)
			{
				NULLPTR_CHECK(value);

				CBaseModelInfo** ptr = CModelInfo::ms_modelInfoPtrs;
				NULLPTR_CHECK(ptr);

				for(int i = 0; i < Math::Min(value->Length, MaxModelInfos); i++)
					ptr[i] = value[i] ? value[i]->NativeModelInfo : nullptr;
			}
		}

	public:
		static IVBaseModelInfo^ GetModelInfo(uint32_t hashKey, [OutAttribute] int% index);
		static IVPedModelInfo^ AddPedModel(String^ modelName);
		static IVVehicleModelInfo^ AddVehicleModel(String^ modelName);
		static IVBaseModelInfo^ AddAtomicModel(String^ modelName);
		static void Initialise();

		/// <summary>
		/// Returns the same as the "index" out-parameter of the "GetModelInfo" function would, but this creates no garbage collection allocations.
		/// </summary>
		/// <param name="hashKey">The hash key to get the index from.</param>
		/// <returns>The index from the given hask key. Returns -1 if the index could not be found or if the given hash key is invalid.</returns>
		static int GetIndexFromHashKey(uint32_t hashKey);

		/// <summary>
		/// Gets one model info. Faster than <see cref="ModelInfos"/>, which creates an instance for each.
		/// </summary>
		/// <param name="index">The index, from 0 to 30999.</param>
		/// <returns>The model info, or null if there is none with this index.</returns>
		static IVBaseModelInfo^ GetModelInfoFromIndex(int index);

	};
}