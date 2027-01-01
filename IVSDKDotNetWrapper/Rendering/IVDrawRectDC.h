#pragma once

namespace IVSDKDotNet
{
	public ref class IVDrawRectDC : IVBaseDC
	{
	public:
		/// <summary>
		/// Draws a rectangle on screen. Also works in main menu.
		/// </summary>
		/// <param name="rect">The rectangle. Coordinates are in pixels.</param>
		/// <param name="color">The color of the rectangle.</param>
		/// <returns>The draw command. Only valid during the current frame: call Add right away and create a new one every frame.</returns>
		static IVDrawRectDC^ Create(RectangleF rect, Color color);

	internal:
		IVDrawRectDC(CDrawRectDC* nativePtr);

	internal:
		CDrawRectDC* NativeDC;
	};
}