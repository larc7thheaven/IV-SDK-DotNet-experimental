// Checks how the arguments and the result of a native call are stored. Needs a 32-bit build, like the game:
//   cl /EHsc /std:c++17 /I ..\IVSDK NativeContextTests.cpp
#include <math.h>
#include <stddef.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>

#define VALIDATE_OFFSET(struc, member, offset) static_assert(offsetof(struc, member) == offset, "wrong offset of " #member)
#include "CVector.h"
#include "CQuaternion.h"
#include "CNativeContext.h"

static int s_failures = 0;
#define CHECK(condition) do { if (!(condition)) { s_failures++; printf("FAILED line %d: %s\n", __LINE__, #condition); } } while (0)

static void ArgumentsAreStoredInOrder()
{
    CNativeContext context;
    CHECK(context.Push(-5));
    CHECK(context.Push(2.5f));
    CHECK(context.Push("text"));

    CHECK(context.m_nArgCount == 3);
    CHECK(context.GetArgument<int>(0) == -5);
    CHECK(context.GetArgument<float>(1) == 2.5f);
    CHECK(strcmp(context.GetArgument<const char*>(2), "text") == 0);
}
static void SmallArgumentsFillAWholeSlot()
{
    CNativeContext context;
    memset(context.m_TempStack, 0xFF, sizeof(context.m_TempStack)); // what an earlier call could have left

    CHECK(context.Push(true));
    CHECK(context.Push((uint8_t)7));
    CHECK(context.GetArgument<uint32_t>(0) == 1);
    CHECK(context.GetArgument<uint32_t>(1) == 7);
}
static void TooMuchIsRefused()
{
    CNativeContext context;
    CHECK(!context.Push(1.0)); // 8 bytes
    CHECK(context.m_nArgCount == 0);

    for (int i = 0; i < CNativeContext::MaxNativeParams; i++)
        CHECK(context.Push(i));

    CHECK(!context.Push(16));
    CHECK(context.m_nArgCount == CNativeContext::MaxNativeParams);
    CHECK(context.GetArgument<int>(15) == 15);
}
static void ResultIsZeroWhenTheNativeGivesNone()
{
    CNativeContext context;
    CHECK(context.GetResult<int>() == 0);
    CHECK(context.GetResult<const char*>() == nullptr);

    CHECK(context.SetResult<float>(0, 1.5f));
    CHECK(context.GetResult<float>() == 1.5f);
}
static void VectorsAreCopiedBackToTheCaller()
{
    CVector position = { 0.0f, 0.0f, 0.0f };
    CNativeContext context;
    context.m_pOriginalData[0] = &position;
    context.m_TemporaryData[0] = { 1.0f, 2.0f, 3.0f, 4.0f };
    context.m_nDataCount = 1;

    context.GetResult<int>();

    CHECK(position.x == 1.0f && position.y == 2.0f && position.z == 3.0f);
    CHECK(context.m_nDataCount == 0);
}
static void ContextOfTheGameCanHaveNoBuffers()
{
    CNativeCallContext context = {};
    CHECK(context.GetArgument<int>(0) == 0);
    CHECK(!context.SetResult<int>(0, 1));
}

int main()
{
    ArgumentsAreStoredInOrder();
    SmallArgumentsFillAWholeSlot();
    TooMuchIsRefused();
    ResultIsZeroWhenTheNativeGivesNone();
    VectorsAreCopiedBackToTheCaller();
    ContextOfTheGameCanHaveNoBuffers();

    printf(s_failures ? "%d native context checks failed\n" : "All native context checks passed\n", s_failures);
    return s_failures ? 1 : 0;
}
