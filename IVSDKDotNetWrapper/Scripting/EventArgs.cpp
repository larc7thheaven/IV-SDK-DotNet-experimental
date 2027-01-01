#include "pch.h"
#include "EventArgs.h"

namespace IVSDKDotNet {

	IVKeyEventArgs::IVKeyEventArgs(int keyValue, Keys keyCode, Keys keyData, Keys modifiers, bool control, bool alt, bool shift)
	{
		KeyValue = keyValue;
		KeyCode = keyCode;
		KeyData = keyData;
		m_eModifiers = modifiers;
		Control = control;
		Alt = alt;
		Shift = shift;
	}

}
