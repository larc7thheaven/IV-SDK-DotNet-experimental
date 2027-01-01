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
	UIntPtr IVPool::GetFromHandle(uint32_t handle)
	{
		NULLPTR_CHECK_WITH_RETURN(NativePool, UIntPtr::Zero);

		// A handle is (slot << 8 | flags), 0x80 marks a free slot. The game does not check the slot, so a garbage handle would
		// read outside the pool, and the handle of a free slot would return the deleted object
		if ((handle >> 8) >= GetNativePool<uint32_t>()->m_nCount || (handle & 0x80))
			return UIntPtr::Zero;

		uint32_t* ptr = GetNativePool<uint32_t>()->GetAt(handle);
		NULLPTR_CHECK_WITH_RETURN(ptr, UIntPtr::Zero);
		return UIntPtr(ptr);
	}
	uint32_t IVPool::GetHandle(UIntPtr pObject)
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

	// The game creates its pools while loading, until then there is nothing to wrap
	template<typename T>
	static IVPool^ WrapPool(T* pool, ePool type)
	{
		return pool ? gcnew IVPool(pool, type) : nullptr;
	}

	IVPool^ IVPool::GetFromType(ePool type)
	{
		switch(type)
		{
			case ePool::PedPool: return WrapPool(CPools::ms_pPedPool, type);
			case ePool::VehiclePool: return WrapPool(CPools::ms_pVehiclePool, type);
			case ePool::ObjectPool: return WrapPool(CPools::ms_pObjectPool, type);
			case ePool::BuildingPool: return WrapPool(CPools::ms_pBuildingPool, type);
			case ePool::CameraPool: return WrapPool(CPools::ms_pCameraPool, type);
			case ePool::TaskPool: return WrapPool(CPools::ms_pTaskPool, type);
			case ePool::InteriorInstPool: return WrapPool(CPools::ms_pInteriorInstPool, type);
			case ePool::VehicleStructPool: return WrapPool(CPools::ms_pVehicleStructPool, type);
			case ePool::PedMoveBlendPool: return WrapPool(CPools::ms_pPedMoveBlendPool, type);
			case ePool::DummyPedPool: return WrapPool(CPools::ms_pDummyPedPool, type);
			case ePool::DummyTaskPool: return WrapPool(CPools::ms_pDummyTaskPool, type);
			case ePool::UnkPedDataPool: return WrapPool(CPools::ms_pUnkPedDataPool, type);
			case ePool::PedIntelligencePool: return WrapPool(CPools::ms_pPedIntelligencePool, type);
			case ePool::AnimBlenderPool: return WrapPool(CPools::ms_pAnimBlenderPool, type);
			case ePool::FragInstNMGtaPool: return WrapPool(CPools::ms_pFragInstNMGtaPool, type);
			case ePool::PedDataPool: return WrapPool(CPools::ms_pPedDataPool, type);
			case ePool::QuadTreeNodePool: return WrapPool(CPools::ms_pQuadTreeNodePool, type);
			case ePool::TxdPool: return WrapPool(CPools::ms_pTxdPool, type);
			case ePool::IplPool: return WrapPool(CPools::ms_pIplPool, type);
			case ePool::PedTargettingPool: return WrapPool(CPools::ms_pPedTargettingPool, type);
			case ePool::StuntJumpPool: return WrapPool(CStuntJumpManager::mp_poolStuntJumps, type);
			case ePool::ScriptStorePool: return WrapPool(CPools::ms_pScriptStorePool, type);
		}

		return nullptr;
	}

	template<typename T>
	CPool<T>* IVPool::GetNativePool()
	{
		return (CPool<T>*)NativePool;
	}

}