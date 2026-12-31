#include "pch.h"
#include "ManagedD3D9.h"
#include <msclr/lock.h>

// - - - Helpers - - -
bool ManagedD3D9::FinishTextureCreation(HRESULT hr, IDirect3DTexture9* texture, IntPtr% texturePtr, int% textureWidth, int% textureHeight, eResult% result)
{
	texturePtr = IntPtr::Zero;
	textureWidth = 0;
	textureHeight = 0;

	if (hr != S_OK)
	{
		result = (eResult)hr;
		return false;
	}

	// Two references: one for the script, which can release its texture while the current frame still draws it, and one for
	// the manager, which releases what is left after the script was aborted
	texture->AddRef();
	{
		msclr::lock l(s_references);
		s_references[IntPtr(texture)] = 2;
	}

	// Get the texture surface description
	D3DSURFACE_DESC imageDesc;
	texture->GetLevelDesc(0, &imageDesc);

	result = eResult::OK;
	texturePtr = IntPtr(texture);
	textureWidth = imageDesc.Width;
	textureHeight = imageDesc.Height;
	return true;
}

// - - - Methods / Functions - - -
bool ManagedD3D9::CreateTextureFromFile(String^ fileName, [OutAttribute] IntPtr% texturePtr, [OutAttribute] int% textureWidth, [OutAttribute] int% textureHeight, [OutAttribute] eResult% result)
{
	if (ImGui::GetCurrentContext() == nullptr)
	{
		result = eResult::ImGuiNotInitialized;
		texturePtr = IntPtr::Zero;
		textureWidth = 0;
		textureHeight = 0;
		return false;
	}
	if (String::IsNullOrWhiteSpace(fileName))
	{
		result = eResult::InvalidName;
		texturePtr = IntPtr::Zero;
		textureWidth = 0;
		textureHeight = 0;
		return false;
	}

	msclr::interop::marshal_context ctx;

	// Try create texture
	PDIRECT3DTEXTURE9 texture = nullptr;
	HRESULT hr = D3DXCreateTextureFromFileExA(rage::g_pDirect3DDevice, ctx.marshal_as<const char*>(fileName), D3DX_DEFAULT_NONPOW2, D3DX_DEFAULT_NONPOW2, D3DX_DEFAULT, 0, D3DFMT_UNKNOWN, D3DPOOL_MANAGED, D3DX_DEFAULT, D3DX_DEFAULT, 0, NULL, NULL, &texture);

	if (hr != S_OK)
		WRITE_TO_DEBUG_OUTPUT(String::Format("Failed to create texture from file {0}! HRESULT: {1}", Path::GetFileName(fileName), hr));

	return FinishTextureCreation(hr, texture, texturePtr, textureWidth, textureHeight, result);
}
bool ManagedD3D9::CreateTextureFromMemory(array<System::Byte>^ data, [OutAttribute] IntPtr% texturePtr, [OutAttribute] int% textureWidth, [OutAttribute] int% textureHeight, [OutAttribute] eResult% result)
{
	if (ImGui::GetCurrentContext() == nullptr)
	{
		result = eResult::ImGuiNotInitialized;
		texturePtr = IntPtr::Zero;
		textureWidth = 0;
		textureHeight = 0;
		return false;
	}
	if (data == nullptr || data->Length == 0)
	{
		result = eResult::InvalidData;
		texturePtr = IntPtr::Zero;
		textureWidth = 0;
		textureHeight = 0;
		return false;
	}

	// Pin managed array
	pin_ptr<System::Byte> pinnedData = &data[0];
	unsigned char* pby = pinnedData;
	void* dataPtr = reinterpret_cast<void*>(pby);

	msclr::interop::marshal_context ctx;

	// Try create texture
	PDIRECT3DTEXTURE9 texture = nullptr;
	HRESULT hr = D3DXCreateTextureFromFileInMemoryEx(rage::g_pDirect3DDevice, dataPtr, data->Length, D3DX_DEFAULT_NONPOW2, D3DX_DEFAULT_NONPOW2, D3DX_DEFAULT, 0, D3DFMT_UNKNOWN, D3DPOOL_MANAGED, D3DX_DEFAULT, D3DX_DEFAULT, 0, NULL, NULL, &texture);

	if (hr != S_OK)
		WRITE_TO_DEBUG_OUTPUT(String::Format("Failed to create texture from memory! HRESULT: {0}", hr));

	return FinishTextureCreation(hr, texture, texturePtr, textureWidth, textureHeight, result);
}
bool ManagedD3D9::ReleaseTexture(IntPtr% texturePtr)
{
	if (texturePtr == IntPtr::Zero)
		return false;

	{
		msclr::lock l(s_references);

		int references;
		if (s_references->TryGetValue(texturePtr, references))
		{
			// Released completely before: the memory does not belong to the texture anymore
			if (references == 0)
			{
				texturePtr = IntPtr::Zero;
				return false;
			}

			s_references[texturePtr] = references - 1;
		}
	}

	((PDIRECT3DTEXTURE9)texturePtr.ToPointer())->Release();
	texturePtr = IntPtr::Zero;
	return true;
}
bool ManagedD3D9::IsTextureValid(IntPtr texturePtr)
{
	PDIRECT3DTEXTURE9 texture = (PDIRECT3DTEXTURE9)texturePtr.ToPointer();

	if (!texture)
		return false;

	{
		msclr::lock l(s_references);

		int references;
		if (s_references->TryGetValue(texturePtr, references))
			return references > 0;
	}

	// Not created by us (for example a texture of the game): all that can be done is to ask it
	texture->AddRef();
	return texture->Release() > 0;
}
