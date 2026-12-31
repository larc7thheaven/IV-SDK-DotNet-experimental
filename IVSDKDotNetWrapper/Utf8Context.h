#pragma once

#include <vcclr.h>

// ImGui reads and returns UTF-8. The marshal_context of msclr converts to the ANSI code page of the system instead, which
// showed every character outside of ASCII wrong (and did not find font files in such folders).
// The converted strings live as long as this object.
class Utf8Context
{
public:
	Utf8Context() = default;
	Utf8Context(const Utf8Context&) = delete;
	Utf8Context& operator=(const Utf8Context&) = delete;
	~Utf8Context()
	{
		for (char* buffer : m_buffers)
			delete[] buffer;
	}

	// Returns nullptr for null, like marshal_context
	const char* ToUtf8(String^ text)
	{
		if (text == nullptr)
			return nullptr;

		int size = text->Length * 3; // the most a UTF-16 code unit can need
		char* buffer = new char[size + 1];
		m_buffers.push_back(buffer);

		int length = 0;
		if (size > 0)
		{
			pin_ptr<const wchar_t> characters = PtrToStringChars(text);
			length = WideCharToMultiByte(CP_UTF8, 0, characters, text->Length, buffer, size, nullptr, nullptr);
		}

		buffer[length] = 0;
		return buffer;
	}

	// Null becomes an empty string
	std::string ToUtf8String(String^ text)
	{
		const char* converted = ToUtf8(text);
		return converted ? std::string(converted) : std::string();
	}

	static String^ FromUtf8(const char* text)
	{
		if (!text || !text[0])
			return String::Empty;

		return gcnew String(reinterpret_cast<signed char*>(const_cast<char*>(text)), 0, (int)strlen(text), System::Text::Encoding::UTF8);
	}

private:
	std::vector<char*> m_buffers;
};
