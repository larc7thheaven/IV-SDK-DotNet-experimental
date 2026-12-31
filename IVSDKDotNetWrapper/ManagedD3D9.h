#pragma once

// Internal only
private ref class ManagedD3D9
{
public:
	static bool CreateTextureFromFile(String^ fileName, [OutAttribute] IntPtr% texturePtr, [OutAttribute] int% textureWidth, [OutAttribute] int% textureHeight, [OutAttribute] eResult% result);
	static bool CreateTextureFromMemory(array<System::Byte>^ data, [OutAttribute] IntPtr% texturePtr, [OutAttribute] int% textureWidth, [OutAttribute] int% textureHeight, [OutAttribute] eResult% result);
	static bool ReleaseTexture(IntPtr% texturePtr);
	static bool IsTextureValid(IntPtr texturePtr);

private:
	static bool FinishTextureCreation(HRESULT hr, IDirect3DTexture9* texture, IntPtr% texturePtr, int% textureWidth, int% textureHeight, eResult% result);

	// References still held for each texture created here. 0: the texture is gone, and its address must not be touched.
	static initonly System::Collections::Generic::Dictionary<IntPtr, int>^ s_references = gcnew System::Collections::Generic::Dictionary<IntPtr, int>();
};