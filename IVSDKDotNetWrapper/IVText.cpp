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
}

namespace IVSDKDotNet
{
    // Sets the text of a label. Text that is longer than the label's original text is shown in full through TextOverrides;
    // writing it into the game's text table would overwrite the following labels (garbled text, possible crashes).
    void IVText::WriteLabelText(const wchar_t* lookedUp, String^ newText, String^ labelName)
    {
        if (!lookedUp)
            return;

        wchar_t* label = TextOverrides::GetTableLabel(lookedUp);

        pin_ptr<const wchar_t> text = PtrToStringChars(newText);
        size_t length = (size_t)newText->Length;
        size_t room = 0;
        int useOverride = 0;

        if (TextOverrides::IsTooLong(label, text, length, &room))
        {
            // All labels that do not exist share one text, replacing it would show newText in their place, too
            if (NativeText->Get("IVSDKDOTNET_NO_SUCH_LABEL") != lookedUp)
            {
                int status = TextOverrides::InstallHooks((void*)AddressSetter::Get("CText", "Get"), (void*)AddressSetter::Get("CText", "Get_2"));
                useOverride = status == MH_OK;

                if (!useOverride && !s_hookFailureLogged)
                {
                    s_hookFailureLogged = true;
                    Logger::LogError(String::Format("[IVText] Could not hook the text lookup of the game, texts that are longer than their label get cut off. Details: {0}", gcnew String(MH_StatusToString((MH_STATUS)status))));
                }
            }
        }

        if (TextOverrides::Write(label, text, length, useOverride) == TextOverrides::WRITE_TRUNCATED)
            Logger::LogWarning(String::Format("[IVText] Text for label {0} is {1} characters long but the label only has room for {2}, so it was truncated (written by {3}). Later truncations of this label are not logged.",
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
        WriteLabelText(NativeText->Get(ctx.marshal_as<const char*>(ident)), newText, ident);
    }
    void IVText::ReplaceTextOfTextLabel(uint32_t hash, String^ newText)
    {
        NULLPTR_CHECK(NativeText);
        NULLPTR_CHECK(newText);

        WriteLabelText(NativeText->Get(hash, NULL), newText, hash.ToString("X8"));
    }

}