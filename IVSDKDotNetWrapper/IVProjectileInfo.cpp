#include "pch.h"
#include "IVProjectileInfo.h"

namespace IVSDKDotNet
{

	// - - - Methods / Functions - - -
	bool IVProjectileInfo::AddProjectile(IVEntity^ pEntProjOwner, int projType, IVMatrix pMatrix, Vector3 vecStart, Vector3 vecEnd, IVEntity^ pTargetEntity, bool noMPSync, IVObject^ pProjectileObject)
	{
		CVector nVecStart = Vector3ToCVector(vecStart);
		CVector nVecEnd = Vector3ToCVector(vecEnd);

		bool result = CProjectileInfo::AddProjectile(
			pEntProjOwner == nullptr ? nullptr : pEntProjOwner->NativeEntity,
			projType,
			&pMatrix.ToCMatrix(),
			&nVecStart,
			&nVecEnd,
			pTargetEntity == nullptr ? nullptr : pTargetEntity->NativeEntity,
			noMPSync,
			pProjectileObject == nullptr ? nullptr : pProjectileObject->NativeObject);
		return result;
	}

}