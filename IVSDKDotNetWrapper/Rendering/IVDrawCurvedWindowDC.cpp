#include "pch.h"
#include "IVDrawCurvedWindowDC.h"

namespace IVSDKDotNet
{

	// - - - Constructor - - -
	IVDrawCurvedWindowDC::IVDrawCurvedWindowDC(CDrawCurvedWindowDC* nativePtr) : IVBaseDC(nativePtr)
	{
		NULLPTR_CHECK(nativePtr);
		NativeDC = nativePtr;
	}

	// - - - Methods / Functions - - -
	IVDrawCurvedWindowDC^ IVDrawCurvedWindowDC::Create(Vector2 pos, SizeF size, Color color)
	{
		CVector2D vec = Vector2ToCVector2D(pos);

		CRGBA c = CRGBA();
		c.r = color.R;
		c.g = color.G;
		c.b = color.B;
		c.a = color.A;

		// Draw commands live in the game's own per-frame memory, which the game frees: nothing to delete here
		CDrawCurvedWindowDC* dc = new(0) CDrawCurvedWindowDC(&vec, size.Width, size.Height, c);

		return gcnew IVDrawCurvedWindowDC(dc);
	}

}