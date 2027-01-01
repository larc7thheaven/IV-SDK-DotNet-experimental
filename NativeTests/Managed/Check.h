#pragma once

public ref class Check abstract sealed
{
public:
	static int Failures = 0;

	static void AreEqual(Object^ expected, Object^ actual, int line)
	{
		if (Object::Equals(expected, actual))
			return;

		Failures++;
		Console::WriteLine("FAILED line {0}: expected <{1}>, got <{2}>", line, expected, actual);
	}
};
#define ARE_EQUAL(expected, actual) Check::AreEqual(expected, actual, __LINE__)
#define IS_TRUE(actual) Check::AreEqual(true, actual, __LINE__)
#define IS_FALSE(actual) Check::AreEqual(false, actual, __LINE__)
