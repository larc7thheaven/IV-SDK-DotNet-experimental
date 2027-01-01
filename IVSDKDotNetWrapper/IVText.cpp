#include "pch.h"
#include "IVText.h"
#include <vcclr.h>
#include "TextOverrides.h"

namespace
{
    // Names the first method on the stack outside this wrapper, so a truncation warning says which mod wrote the text.
    System::String^ DescribeCaller()
    {
        try
        {
            System::Reflection::Assembly^ self = System::Reflection::Assembly::GetExecutingAssembly();
            array<System::Diagnostics::StackFrame^>^ frames = (gcnew System::Diagnostics::StackTrace(1, false))->GetFrames();
            if (frames)
            {
                for each (System::Diagnostics::StackFrame^ frame in frames)
                {
                    System::Reflection::MethodBase^ method = frame->GetMethod();
                    if (!method || !method->DeclaringType || method->DeclaringType->Assembly == self)
                        continue;
                    return System::String::Format("{0}.{1} in {2}", method->DeclaringType->FullName, method->Name, method->DeclaringType->Assembly->GetName()->Name);
                }
            }
        }
        catch (System::Exception^) {}
        return "unknown caller";
    }

    // The address of a game function and its first bytes, which show if it is the expected one and if another mod has hooked it
    System::String^ DescribeFunction(uintptr_t address)
    {
        unsigned char bytes[12];
        SIZE_T read = 0;
        if (!ReadProcessMemory(GetCurrentProcess(), (LPCVOID)address, bytes, sizeof(bytes), &read) || read != sizeof(bytes))
            return System::String::Format("0x{0:X} (cannot be read)", (unsigned int)address);

        System::Text::StringBuilder^ text = gcnew System::Text::StringBuilder();
        text->AppendFormat("0x{0:X}:", (unsigned int)address);
        for (size_t i = 0; i < sizeof(bytes); i++)
            text->AppendFormat(" {0:X2}", bytes[i]);
        return text->ToString();
    }
}

namespace IVSDKDotNet
{
    // Hooks the text lookup of the game, if that has not happened yet. Returns false when it cannot be hooked.
    bool IVText::InstallHooks(String^ labelName)
    {
        uintptr_t getByName = (uintptr_t)AddressSetter::Get("CText", "Get");
        uintptr_t getByHash = (uintptr_t)AddressSetter::Get("CText", "Get_2");

        // Read before they are hooked
        String^ functions = s_hookSuccessLogged || s_hookFailureLogged ? nullptr : String::Format("Get {0}, Get_2 {1}", DescribeFunction(getByName), DescribeFunction(getByHash));

        int status = TextOverrides::InstallHooks((void*)getByName, (void*)getByHash, (TextOverrides::HashNameT)AddressSetter::Get("rage", "atStringHash"));
        if (status == MH_OK)
        {
            if (!s_hookSuccessLogged)
            {
                s_hookSuccessLogged = true;
                Logger::Log(String::Format("[IVText] Texts of mods are shown in full from now on, also when they are longer than their label. First one: {0}. {1}", labelName, functions));
            }
            return true;
        }

        if (!s_hookFailureLogged)
        {
            s_hookFailureLogged = true;
            Logger::LogError(String::Format("[IVText] Could not hook the text lookup of the game, texts that are longer than their label get cut off. Details: {0}. {1}", gcnew String(MH_StatusToString((MH_STATUS)status)), functions));
        }
        return false;
    }

    // Sets the text of a label. Text that is longer than the label's original text, or whose label does not exist, is shown
    // through TextOverrides; writing it into the game's text table would overwrite the following labels (garbled text,
    // possible crashes).
    void IVText::WriteLabelText(const wchar_t* lookedUp, uint32_t hash, String^ newText, String^ labelName)
    {
        if (!lookedUp)
            return;

        pin_ptr<const wchar_t> text = PtrToStringChars(newText);
        size_t length = (size_t)newText->Length;

        // All labels that do not exist share one text
        wchar_t* label = TextOverrides::GetTableLabel(lookedUp);
        const wchar_t* missingText = NativeText->Get("IVSDKDOTNET_NO_SUCH_LABEL");
        if (!label || label == missingText)
        {
            if (InstallHooks(labelName))
                TextOverrides::WriteMissing(hash, missingText, text, length);
            else if (!s_missingLabelLogged)
            {
                s_missingLabelLogged = true;
                Logger::LogWarning(String::Format("[IVText] The game has no label {0}, so its text cannot be set (written by {1}). Later ones are not logged.", labelName, DescribeCaller()));
            }
            return;
        }

        size_t room = 0;
        int useOverride = TextOverrides::IsTooLong(label, text, length, &room) && InstallHooks(labelName);

        if (TextOverrides::Write(label, text, length, useOverride) == TextOverrides::WRITE_TRUNCATED)
            Logger::LogWarning(String::Format("[IVText] Text for label {0} is {1} characters long but the label only has room for {2}, so it was truncated (written by {3}). The reason is the failed hook logged above. Later truncations of this label are not logged.",
                labelName, newText->Length, (int)room, DescribeCaller()));
    }

    // - - - Constructor - - -
    IVText::IVText(CText* nativePtr)
    {
        NULLPTR_CHECK(nativePtr);
        NativeText = nativePtr;
    }

    // - - - Methods / Functions - - -
    String^ IVText::Get(String^ ident)
    {
        NULLPTR_CHECK_WITH_RETURN(NativeText, String::Empty);
        CHECK_NULL_OR_WHITESPACE_STRING_WITH_RETURN(ident, String::Empty);

        msclr::interop::marshal_context ctx;
        return gcnew String(NativeText->Get(ctx.marshal_as<const char*>(ident)));
    }
    String^ IVText::Get(uint32_t hash, String^ ident)
    {
        NULLPTR_CHECK_WITH_RETURN(NativeText, String::Empty);
        CHECK_NULL_OR_WHITESPACE_STRING_WITH_RETURN(ident, String::Empty);

        msclr::interop::marshal_context ctx;
        return gcnew String(NativeText->Get(hash, ctx.marshal_as<const char*>(ident)));
    }

    void IVText::ReplaceTextOfTextLabel(String^ ident, String^ newText)
    {
        NULLPTR_CHECK(NativeText);
        NULLPTR_CHECK(ident);
        NULLPTR_CHECK(newText);

        msclr::interop::marshal_context ctx;
        const char* name = ctx.marshal_as<const char*>(ident);
        WriteLabelText(NativeText->Get(name), rage::atStringHash(name), newText, ident);
    }
    void IVText::ReplaceTextOfTextLabel(uint32_t hash, String^ newText)
    {
        NULLPTR_CHECK(NativeText);
        NULLPTR_CHECK(newText);

        WriteLabelText(NativeText->Get(hash, NULL), hash, newText, hash.ToString("X8"));
    }

}