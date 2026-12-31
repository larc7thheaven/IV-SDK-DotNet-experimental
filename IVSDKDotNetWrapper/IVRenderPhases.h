#pragma once

namespace IVSDKDotNet
{
	public value struct IVRenderPhases
	{
	public:
		// TODO: m_aRenderPhases is not exposed

	public:
		static IVRenderPhases FromUIntPtr(UIntPtr ptr);
		UIntPtr GetUIntPtr();

	internal:
		IVRenderPhases(tRenderPhases* nativePtr);

	internal:
		tRenderPhases* NativeRenderPhases;
	};
}