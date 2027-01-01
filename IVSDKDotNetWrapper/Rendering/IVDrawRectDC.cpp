#include "pch.h"
#include "IVDrawRectDC.h"

namespace IVSDKDotNet
{

	// - - - Constructor - - -
	IVDrawRectDC::IVDrawRectDC(CDrawRectDC* nativePtr) : IVBaseDC(nativePtr)
	{
		NULLPTR_CHECK(nativePtr);
		NativeDC = nativePtr;
	}

	// - - - Methods / Functions - - -
	IVDrawRectDC^ IVDrawRectDC::Create(RectangleF rect, Color color)
	{
		CRect cRect;
		cRect.left = rect.X;
		cRect.right = rect.Right;
		cRect.top = rect.Y;
		cRect.bottom = rect.Bottom;

		CRGBA c = CRGBA();
		c.r = color.R;
		c.g = color.G;
		c.b = color.B;
		c.a = color.A;

		// Draw commands live in the game's own per-frame memory, which the game frees: nothing to delete here
		CDrawRectDC* dc = new(0) CDrawRectDC(&cRect, c);

		return gcnew IVDrawRectDC(dc);
	}

}