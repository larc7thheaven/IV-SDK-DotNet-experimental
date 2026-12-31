#include "pch.h"
#include "IVPool.h"

namespace IVSDKDotNet
{

	// - - - Constructor - - -
	template<typename T>
	IVPool::IVPool(T* nativePtr, ePool type)
	{
		NativePool = (uint32_t*)nativePtr;
		PoolType = type;
	}

	// - - - Methods / Functions - - -
	UIntPtr IVPool::Get(int slot)
	{
		if (!IsValid(slot))
			return UIntPtr::Zero;

		uint32_t* ptr = GetNativePool<uint32_t>()->Get(slot);
		NULLPTR_CHECK_WITH_RETURN(ptr, UIntPtr::Zero);
		return UIntPtr(ptr);
	}
	UIntPtr IVPool::GetAt(uint32_t nHandle)
	{
		NULLPTR_CHECK_WITH_RETURN(NativePool, UIntPtr::Zero);

		// A handle is (slot << 8 | flags), 0x80 marks a free slot. The game does not check the slot, so a garbage handle would
		// read outside the pool, and the handle of a free slot would return the deleted object
		if ((nHandle >> 8) >= GetNativePool<uint32_t>()->m_nCount || (nHandle & 0x80))
			return UIntPtr::Zero;

		uint32_t* ptr = GetNativePool<uint32_t>()->GetAt(nHandle);
		NULLPTR_CHECK_WITH_RETURN(ptr, UIntPtr::Zero);
		return UIntPtr(ptr);
	}
	uint32_t IVPool::GetIndex(UIntPtr pObject)
	{
		NULLPTR_CHECK_WITH_RETURN(NativePool, 0);
		UINTPTR_ZERO_CHECK_WITH_RETURN(pObject, 0);

		// The game calculates a handle for any pointer. The one of a deleted object matches its free slot, so natives would then
		// work with the deleted object (scripts keep vehicles and peds longer than the game does).
		CPool<uint32_t>* pool = GetNativePool<uint32_t>();
		uintptr_t object = (uintptr_t)pObject.ToPointer();
		uintptr_t first = (uintptr_t)pool->m_pObjects;
		if (object < first || pool->m_nEntrySize == 0)
			return 0;

		uintptr_t slot = (object - first) / pool->m_nEntrySize;
		if (slot >= pool->m_nCount || !pool->IsValid((int)slot))
			return 0;

		return pool->GetIndex((uint32_t*)pObject.ToPointer());
	}
	UIntPtr IVPool::New()
	{
		NULLPTR_CHECK_WITH_RETURN(NativePool, UIntPtr::Zero);
		return UIntPtr(GetNativePool<uint32_t>()->New());
	}
	bool IVPool::IsValid(int slot)
	{
		NULLPTR_CHECK_WITH_RETURN(NativePool, false);

		CPool<uint32_t>* pool = GetNativePool<uint32_t>();
		return slot >= 0 && (uint32_t)slot < pool->m_nCount && pool->IsValid(slot);
	}

	IVPool^ IVPool::GetFromType(ePool type)
	{
		switch(type)
		{
			case ePool::PedPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pPedPool, nullptr);
				return gcnew IVPool(CPools::ms_pPedPool, type);
			}
			case ePool::VehiclePool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pVehiclePool, nullptr);
				return gcnew IVPool(CPools::ms_pVehiclePool, type);
			}
			case ePool::ObjectPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pObjectPool, nullptr);
				return gcnew IVPool(CPools::ms_pObjectPool, type);
			}
			case ePool::BuildingPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pBuildingPool, nullptr);
				return gcnew IVPool(CPools::ms_pBuildingPool, type);
			}
			case ePool::CameraPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pCameraPool, nullptr);
				return gcnew IVPool(CPools::ms_pCameraPool, type);
			}
			case ePool::TaskPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pTaskPool, nullptr);
				return gcnew IVPool(CPools::ms_pTaskPool, type);
			}
			case ePool::InteriorInstPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pInteriorInstPool, nullptr);
				return gcnew IVPool(CPools::ms_pInteriorInstPool, type);
			}
			case ePool::VehicleStructPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pVehicleStructPool, nullptr);
				return gcnew IVPool(CPools::ms_pVehicleStructPool, type);
			}
			case ePool::PedMoveBlendPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pPedMoveBlendPool, nullptr);
				return gcnew IVPool(CPools::ms_pPedMoveBlendPool, type);
			}
			case ePool::DummyPedPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pDummyPedPool, nullptr);
				return gcnew IVPool(CPools::ms_pDummyPedPool, type);
			}
			case ePool::DummyTaskPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pDummyTaskPool, nullptr);
				return gcnew IVPool(CPools::ms_pDummyTaskPool, type);
			}
			case ePool::UnkPedDataPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pUnkPedDataPool, nullptr);
				return gcnew IVPool(CPools::ms_pUnkPedDataPool, type);
			}
			case ePool::PedIntelligencePool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pPedIntelligencePool, nullptr);
				return gcnew IVPool(CPools::ms_pPedIntelligencePool, type);
			}
			case ePool::AnimBlenderPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pAnimBlenderPool, nullptr);
				return gcnew IVPool(CPools::ms_pAnimBlenderPool, type);
			}
			case ePool::FragInstNMGtaPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pFragInstNMGtaPool, nullptr);
				return gcnew IVPool(CPools::ms_pFragInstNMGtaPool, type);
			}
			case ePool::PedDataPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pPedDataPool, nullptr);
				return gcnew IVPool(CPools::ms_pPedDataPool, type);
			}
			case ePool::QuadTreeNodePool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pQuadTreeNodePool, nullptr);
				return gcnew IVPool(CPools::ms_pQuadTreeNodePool, type);
			}
			case ePool::TxdPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pTxdPool, nullptr);
				return gcnew IVPool(CPools::ms_pTxdPool, type);
			}
			case ePool::IplPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pIplPool, nullptr);
				return gcnew IVPool(CPools::ms_pIplPool, type);
			}
			case ePool::PedTargettingPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pPedTargettingPool, nullptr);
				return gcnew IVPool(CPools::ms_pPedTargettingPool, type);
			}
			case ePool::StuntJumpPool:
			{
				NULLPTR_CHECK_WITH_RETURN(CStuntJumpManager::mp_poolStuntJumps, nullptr);
				return gcnew IVPool(CStuntJumpManager::mp_poolStuntJumps, type);
			}
			case ePool::ScriptStorePool:
			{
				NULLPTR_CHECK_WITH_RETURN(CPools::ms_pScriptStorePool, nullptr);
				return gcnew IVPool(CPools::ms_pScriptStorePool, type);
			}
		}

		return nullptr;
	}

	template<typename T>
	CPool<T>* IVPool::GetNativePool()
	{
		return (CPool<T>*)NativePool;
	}

}