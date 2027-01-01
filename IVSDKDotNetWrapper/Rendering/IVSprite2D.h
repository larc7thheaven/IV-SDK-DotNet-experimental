#pragma once

namespace IVSDKDotNet
{
	public ref class IVSprite2D
	{
	public:
		property IVGrcTexturePC^ Texture
		{
		public:
			IVGrcTexturePC^ get()
			{
				NULLPTR_CHECK_WITH_RETURN(NativeSprite2D, nullptr);
				IVGrcTexturePC^ texture = gcnew IVGrcTexturePC(NativeSprite2D->m_pTexture);
				System::GC::KeepAlive(this);
				return texture;
			}
			void set(IVGrcTexturePC^ value)
			{
				NULLPTR_CHECK(NativeSprite2D);
				NULLPTR_CHECK(value);
				NativeSprite2D->m_pTexture = value->NativeTexturePC;
				System::GC::KeepAlive(this);
			}
		}

	public:
		~IVSprite2D() { this->!IVSprite2D(); }
		!IVSprite2D();

		void SetTexture(String^ sName);
		void Delete();

	public:
		static IVSprite2D^ FromUIntPtr(UIntPtr ptr);
		UIntPtr GetUIntPtr();

	internal:
		IVSprite2D(CSprite2d* nativePtr);
		/// <summary>Wraps a sprite the game returned by value. The copy is freed together with the managed object.</summary>
		static IVSprite2D^ FromCopy(const CSprite2d& sprite);

	private:
		bool m_bOwnsSprite;

	internal:
		CSprite2d* NativeSprite2D;
	};
}