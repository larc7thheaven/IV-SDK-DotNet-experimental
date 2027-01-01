// The arguments and the result of a native function call
class CNativeCallContext
{
public:
	void* m_pReturn;							// 00-04
	uint32_t m_nArgCount;						// 04-08
	void* m_pArgs;								// 08-0C
	uint32_t m_nDataCount;						// 0C-10
	CVector* m_pOriginalData[4];			    // 10-20
	CQuaternion m_TemporaryData[4];		        // 20-60

public:
	template<typename T>
	inline T GetArgument(size_t idx)
	{
		uintptr_t* arguments = (uintptr_t*)m_pArgs;

		if (!arguments)
			return 0;

		return *(T*)&arguments[idx];
	}

	template<typename T>
	inline bool SetResult(size_t idx, T value)
	{
		uintptr_t* returnValues = (uintptr_t*)m_pReturn;

		if (!returnValues)
			return false;

		*(T*)&returnValues[idx] = value;
		return true;
	}
};
VALIDATE_OFFSET(CNativeCallContext, m_pOriginalData, 0x10);
VALIDATE_OFFSET(CNativeCallContext, m_TemporaryData, 0x20);

class CNativeContext : public CNativeCallContext
{
public:
	// Configuration
	enum
	{
		MaxNativeParams = 16,
		ArgSize = 4,
	};

	// Anything temporary that we need
	uint8_t m_TempStack[MaxNativeParams * ArgSize];

public:
	inline CNativeContext()
	{
		// It's okay to point both args and return at
		// the same pointer as the game will handle this
		m_pArgs = &m_TempStack;
		m_pReturn = &m_TempStack;
		m_nArgCount = 0;
		m_nDataCount = 0;

		// A native that is not found or writes no result must not return stack garbage
		memset(m_TempStack, 0, sizeof(m_TempStack));
	}

	template <typename T>
	inline bool Push(T value)
	{
		// Have we reached our argument count?
		if (m_nArgCount == MaxNativeParams)
		{
			// We can only store 16 arguments
			return false;
		}

		// Is the argument too big?
		if (sizeof(T) > ArgSize)
		{
			// We only accept 4 byte or less arguments
			return false;
		}
		else if (sizeof(T) < ArgSize) // Is the argument too small?
		{
			// Reset the argument data
			*(unsigned int*)(m_TempStack + ArgSize * m_nArgCount) = 0;
		}

		// Add to argument to the argument stack
		*(T*)(m_TempStack + ArgSize * m_nArgCount) = value;

		// Increment the total argument count
		m_nArgCount++;

		return true;
	}

	template <typename T>
	inline T GetResult()
	{
		// Copy back any vector results
		while (m_nDataCount > 0)
		{
			m_nDataCount--;
			CVector* pVec3 = m_pOriginalData[m_nDataCount];
			CQuaternion* pVec4 = &m_TemporaryData[m_nDataCount];
			pVec3->x = pVec4->x;
			pVec3->y = pVec4->y;
			pVec3->z = pVec4->z;
		}

		return *(T*)m_TempStack;
	}
};
