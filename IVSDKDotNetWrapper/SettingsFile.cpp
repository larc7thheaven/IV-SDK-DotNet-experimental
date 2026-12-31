// INI Reader / Writer by ItsClonkAndre

#include "pch.h"
#include "SettingsFile.h"

using namespace System::Globalization;

namespace IVSDKDotNet
{

	// =========================================================================
	// ========================== IniSectionValues =============================
	// =========================================================================
	IniSectionValue::IniSectionValue(String^ key, String^ value)
	{
		Values = gcnew Dictionary<String^, String^>();
		Values->Add(key, value);
	}

	// =========================================================================
	// =========================== IniInsertValue ==============================
	// =========================================================================
	IniInsertValue::IniInsertValue(int line, String^ str)
	{
		AtLine = line;
		StringToInsert = str;
	}

	// =========================================================================
	// ============================= SettingsFile ==============================
	// =========================================================================
	SettingsFile::SettingsFile(String^ filePath)
	{
		FilePath = filePath;
		m_dSections = gcnew Dictionary<String^, IniSectionValue^>();
		m_dComments = gcnew List<IniInsertValue^>();
		m_dLateInserts = gcnew List<IniInsertValue^>();
	}

	bool SettingsFile::Save()
	{
		if (!File::Exists(FilePath))
			return false;

		// Write file with content
		File::WriteAllText(FilePath, BuildAndReturnSettingsFileContent());

		return true;
	}
	bool SettingsFile::Load()
	{
		if (!File::Exists(FilePath))
			return false;

		array<String^>^ lines = File::ReadAllLines(FilePath);

		Clear();

		String^ currentSection = String::Empty;
		for (int i = 0; i < lines->Length; i++)
		{
			String^ line = lines[i];

			// Checks
			if (String::IsNullOrWhiteSpace(line)) // Empty line
			{
				m_dComments->Add(gcnew IniInsertValue(i, String::Empty));
				continue;
			}

			// Spaces around a line do not matter: "[Section] " was no section before, so its keys ended up in the previous one
			String^ trimmed = line->Trim();

			if (s_sCommentCharacters->IndexOf(trimmed[0]) != -1) // Comment
			{
				m_dComments->Add(gcnew IniInsertValue(i, line));
				continue;
			}

			// New section
			if (trimmed[0] == '[' && trimmed[trimmed->Length - 1] == ']')
			{
				line = line->Replace("[", "");
				line = line->Replace("]", "");
				line = line->TrimStart()->TrimEnd();

				// A section that appears twice is merged into the first one (Add threw, and the script's ini failed to load)
				if (m_dSections->ContainsKey(line))
					Logger::LogWarning(String::Format("[SettingsFile] {0}: section [{1}] appears more than once (line {2}). Its keys are merged.", FilePath, line, i + 1));
				else
					m_dSections->Add(line, nullptr);
				currentSection = line;

				continue;
			}

			// Section values
			if (line->Contains("="))
			{
				// Split at the first '=' only, so values that contain '=' are kept whole
				array<String^>^ values = line->Split(s_aSeparator, 2, StringSplitOptions::None);

				String^ key = values[0]->TrimStart()->TrimEnd();
				String^ value = values[1]->TrimStart()->TrimEnd();

				if (!String::IsNullOrEmpty(currentSection))
				{
					IniSectionValue^ c = m_dSections[currentSection];

					if (c)
					{
						// Add key and value to SectionValue because it already exists. A key that appears twice keeps the
						// last value (Add threw, and the script's ini failed to load).
						if (c->Values->ContainsKey(key))
							Logger::LogWarning(String::Format("[SettingsFile] {0}: key '{1}' appears more than once in [{2}] (line {3}). The last value is used.", FilePath, key, currentSection, i + 1));
						c->Values[key] = value;
					}
					else
						// Create new SectionValue and add key and value because it does not exists yet.
						m_dSections[currentSection] = gcnew IniSectionValue(key, value);
				}
				else // Key/Value it not within a section. Add to default section.
				{
					if (!m_dSections->ContainsKey("$Default"))
					{
						m_dSections->Add("$Default", gcnew IniSectionValue(key, value));
						continue;
					}

					if (m_dSections["$Default"]->Values->ContainsKey(key))
						Logger::LogWarning(String::Format("[SettingsFile] {0}: key '{1}' appears more than once outside a section (line {2}). The last value is used.", FilePath, key, i + 1));
					m_dSections["$Default"]->Values[key] = value;
				}
			}
			else // Cannot be read, but Save must not drop it
			{
				m_dComments->Add(gcnew IniInsertValue(i, line));
			}

		}

		return true;
	}

	void SettingsFile::Clear()
	{
		m_dSections->Clear();
		m_dComments->Clear();
		m_dLateInserts->Clear();
	}

	array<String^>^ SettingsFile::GetSectionNames()
	{
		if (m_dSections->Count == 0)
			return nullptr;

		List<String^>^ list = gcnew List<String^>();

		for each (String^ key in m_dSections->Keys)
			list->Add(key);

		return list->ToArray();
	}
	array<String^>^ SettingsFile::GetValueNames(String^ section)
	{
		if (String::IsNullOrWhiteSpace(section))
			return nullptr;

		section = section->TrimStart()->TrimEnd();

		if (!DoesSectionExists(section))
			return nullptr;
		if (!m_dSections[section] || !m_dSections[section]->Values) // A section without keys has no values object
			return nullptr;

		List<String^>^ list = gcnew List<String^>();

		for each (String^ key in m_dSections[section]->Values->Keys)
			list->Add(key);

		return list->ToArray();
	}

	// - - - Add - - -
	bool SettingsFile::AddSection(String^ section)
	{
		if (String::IsNullOrWhiteSpace(section))
			return false;

		section = section->TrimStart()->TrimEnd();

		if (m_dSections->ContainsKey(section))
			return false;

		m_dSections->Add(section, nullptr);
		return true;
	}
	bool SettingsFile::AddKeyToSection(String^ section, String^ key)
	{
		if (String::IsNullOrWhiteSpace(section))
			return false;
		if (String::IsNullOrWhiteSpace(key))
			return false;

		section = section->TrimStart()->TrimEnd();
		key = key->TrimStart()->TrimEnd();

		if (!m_dSections->ContainsKey(section))
			return false;

		IniSectionValue^ c = m_dSections[section];

		if (c && c->Values->ContainsKey(key)) // Key already exists in list.
			return false;

		MoveCommentsAfterSection(section);

		if (c)
			// SectionValues exists. Add key and value to SectionValues.
		{
			c->Values->Add(key, "");
		}
		else
			// SectionValues does not exists. Create new SectionValues and add key and value to section values.
		{
			m_dSections[section] = gcnew IniSectionValue(key, "");
		}

		return true;
	}

	// Comments are stored with their line. The ones below a section have to move with the text they belong to when it gets a new key.
	void SettingsFile::MoveCommentsAfterSection(String^ section)
	{
		// Lines up to the end of the section, without comments
		int lines = 0;
		for each (KeyValuePair<String^, IniSectionValue^> entry in m_dSections)
		{
			if (entry.Key != "$Default")
				lines++;
			if (entry.Value)
				lines += entry.Value->Values->Count;
			if (entry.Key == section)
				break;
		}

		for (int i = 0; i < m_dComments->Count; i++)
		{
			if (m_dComments[i]->AtLine - i >= lines)
				m_dComments[i]->AtLine++;
		}
	}

	void SettingsFile::InsertAt(int line, String^ str)
	{
		if (line < 0)
			return;

		m_dLateInserts->Add(gcnew IniInsertValue(line, str));
	}

	// - - - Other - - -
	bool SettingsFile::DoesSectionExists(String^ section)
	{
		if (String::IsNullOrWhiteSpace(section))
			return false;

		section = section->TrimStart()->TrimEnd();

		return m_dSections->ContainsKey(section);
	}
	bool SettingsFile::DoesKeyExists(String^ section, String^ key)
	{
		if (String::IsNullOrWhiteSpace(section))
			return false;
		if (String::IsNullOrWhiteSpace(key))
			return false;

		section = section->TrimStart()->TrimEnd();
		key = key->TrimStart()->TrimEnd();

		if (!m_dSections->ContainsKey(section))
			return false;
		if (!m_dSections[section])
			return false;

		return m_dSections[section]->Values->ContainsKey(key);
	}
	bool SettingsFile::ClearSection(String^ section)
	{
		if (String::IsNullOrWhiteSpace(section))
			return false;

		section = section->TrimStart()->TrimEnd();

		if (!m_dSections->ContainsKey(section))
			return false;

		IniSectionValue^ c = m_dSections[section];

		if (c)
		{
			c->Values->Clear();
			m_dSections[section] = nullptr;
			return true;
		}

		return false;
	}
	int SettingsFile::GetTotalLineCount()
	{
		int totalSections = m_dSections->Count;
		int totalValues = 0;
		int totalComments = m_dComments->Count;
		int totalLateInserts = m_dLateInserts->Count;
		
		// Get number of total values
		for each (KeyValuePair<String^, IniSectionValue^> entry in m_dSections)
		{
			if (entry.Value)
				totalValues += entry.Value->Values->Count;
		}

		return totalSections + totalValues + totalComments + totalLateInserts;
	}

	// - - - Get/Set values - - -
	String^ SettingsFile::GetValue(String^ section, String^ key, String^ defaultValue)
	{
		if (String::IsNullOrWhiteSpace(key))
			return defaultValue;

		key = key->TrimStart()->TrimEnd();

		// Get value from $Default section if it exists
		if (String::IsNullOrWhiteSpace(section))
		{
			if (!m_dSections->ContainsKey("$Default"))
				return defaultValue;
			if (!m_dSections["$Default"]) // ClearSection leaves the section without values
				return defaultValue;
			if (!m_dSections["$Default"]->Values->ContainsKey(key))
				return defaultValue;

			return m_dSections["$Default"]->Values[key];
		}

		section = section->TrimStart()->TrimEnd();

		if (!m_dSections->ContainsKey(section))
			return defaultValue;
		if (!m_dSections[section])
			return defaultValue;
		if (!m_dSections[section]->Values)
			return defaultValue;
		if (!m_dSections[section]->Values->ContainsKey(key))
			return defaultValue;

		return m_dSections[section]->Values[key];
	}
	bool SettingsFile::SetValue(String^ section, String^ key, String^ value)
	{
		if (String::IsNullOrWhiteSpace(key))
			return false;

		key = key->TrimStart()->TrimEnd();

		// Set value in $Default section if it exists
		if (String::IsNullOrWhiteSpace(section))
		{
			if (!m_dSections->ContainsKey("$Default"))
				return false;
			if (!m_dSections["$Default"]) // ClearSection leaves the section without values
				return false;
			if (!m_dSections["$Default"]->Values->ContainsKey(key))
				return false;

			m_dSections["$Default"]->Values[key] = value;
			return true;
		}

		section = section->TrimStart()->TrimEnd();

		if (!m_dSections->ContainsKey(section))
			return false;
		if (!m_dSections[section])
			return false;
		if (!m_dSections[section]->Values)
			return false;
		if (!m_dSections[section]->Values->ContainsKey(key))
			return false;

		m_dSections[section]->Values[key] = value;
		return true;
	}

#pragma region Boolean
	bool SettingsFile::GetBoolean(String^ section, String^ key, bool defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		return str->Equals("true", StringComparison::OrdinalIgnoreCase) || str->Equals("yes", StringComparison::OrdinalIgnoreCase) || str == "1";
	}
	bool SettingsFile::SetBoolean(String^ section, String^ key, bool value)
	{
		return SettingsFile::SetValue(section, key, value.ToString());
	}
#pragma endregion

#pragma region Integer
	Int32 SettingsFile::GetInteger(String^ section, String^ key, int defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		int result;
		if (Int32::TryParse(str, result))
			return result;

		return defaultValue;
	}
	bool SettingsFile::SetInteger(String^ section, String^ key, Int32 value)
	{
		return SettingsFile::SetValue(section, key, value.ToString());
	}
#pragma endregion

#pragma region Unsigned Integer
	UInt32 SettingsFile::GetUInteger(String^ section, String^ key, UInt32 defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		UInt32 result;
		if (UInt32::TryParse(str, result))
			return result;

		return defaultValue;
	}
	bool SettingsFile::SetUInteger(String^ section, String^ key, UInt32 value)
	{
		return SettingsFile::SetValue(section, key, value.ToString());
	}
#pragma endregion

#pragma region Float
	float SettingsFile::GetFloat(String^ section, String^ key, float defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;
		
		float result;
		if (float::TryParse(str, NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, result))
			return result;

		return defaultValue;
	}
	bool SettingsFile::SetFloat(String^ section, String^ key, float value)
	{
		return SettingsFile::SetValue(section, key, value.ToString(CultureInfo::InvariantCulture));
	}
#pragma endregion

#pragma region Double
	double SettingsFile::GetDouble(String^ section, String^ key, double defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		double result;
		if (double::TryParse(str, NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, result))
			return result;

		return defaultValue;
	}
	bool SettingsFile::SetDouble(String^ section, String^ key, double value)
	{
		return SettingsFile::SetValue(section, key, value.ToString(CultureInfo::InvariantCulture));
	}
#pragma endregion

#pragma region Color
	Color SettingsFile::GetColor(String^ section, String^ key, Color defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		array<String^>^ values = str->Split(s_aVectorSeparator, StringSplitOptions::None);

		if (values->Length > 7)
		{
			bool parsing1Succeeded = false;
			bool parsing2Succeeded = false;
			bool parsing3Succeeded = false;
			bool parsing4Succeeded = false;

			int a = 0;
			int r = 0;
			int g = 0;
			int b = 0;

			// Parsing
			if (Int32::TryParse(values[1], a))
				parsing1Succeeded = true;
			if (Int32::TryParse(values[3], r))
				parsing2Succeeded = true;
			if (Int32::TryParse(values[5], g))
				parsing3Succeeded = true;
			if (Int32::TryParse(values[7], b))
				parsing4Succeeded = true;

			if (parsing1Succeeded && parsing2Succeeded && parsing3Succeeded && parsing4Succeeded)
				return Color::FromArgb(a, r, g, b);
		}

		return defaultValue;
	}
	bool SettingsFile::SetColor(String^ section, String^ key, Color value)
	{
		return SettingsFile::SetValue(section, key, String::Format("A:{0}:R:{1}:G:{2}:B:{3}",
			value.A.ToString(),
			value.R.ToString(),
			value.G.ToString(),
			value.B.ToString()));
	}
#pragma endregion

#pragma region Key
	Keys SettingsFile::GetKey(String^ section, String^ key, Keys defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		// A misspelled key in an ini must not end the script that reads it
		Keys result;
		if (Enum::TryParse<Keys>(str, true, result))
			return result;

		Logger::LogWarning(String::Format("[SettingsFile] {0}: '{1}' is not a key name ({2} in [{3}]). Using {4}.", FilePath, str, key, section, defaultValue));
		return defaultValue;
	}
	bool SettingsFile::SetKey(String^ section, String^ key, Keys value)
	{
		return SettingsFile::SetValue(section, key, value.ToString());
	}
#pragma endregion

#pragma region Quaternion
	Quaternion SettingsFile::GetQuaternion(String^ section, String^ key, Quaternion defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		array<String^>^ values = str->Split(s_aVectorSeparator, StringSplitOptions::None);

		if (values->Length > 7)
		{
			bool parsing1Succeeded = false;
			bool parsing2Succeeded = false;
			bool parsing3Succeeded = false;
			bool parsing4Succeeded = false;

			float x = 0.0F;
			float y = 0.0F;
			float z = 0.0F;
			float w = 0.0F;

			// Parsing
			if (float::TryParse(values[1], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, x))
				parsing1Succeeded = true;
			if (float::TryParse(values[3], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, y))
				parsing2Succeeded = true;
			if (float::TryParse(values[5], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, z))
				parsing3Succeeded = true;
			if (float::TryParse(values[7], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, w))
				parsing4Succeeded = true;

			if (parsing1Succeeded && parsing2Succeeded && parsing3Succeeded && parsing4Succeeded)
				return Quaternion(x, y, z, w);
		}

		return defaultValue;
	}
	bool SettingsFile::SetQuaternion(String^ section, String^ key, Quaternion value)
	{
		CultureInfo^ invariantCulture = CultureInfo::InvariantCulture;
		return SettingsFile::SetValue(section, key, String::Format("X:{0}:Y:{1}:Z:{2}:W:{3}",
			value.X.ToString(s_cInvariantCulture),
			value.Y.ToString(s_cInvariantCulture),
			value.Z.ToString(s_cInvariantCulture),
			value.W.ToString(s_cInvariantCulture)));
	}
#pragma endregion

#pragma region Vector2
	Vector2 SettingsFile::GetVector2(String^ section, String^ key, Vector2 defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		array<String^>^ values = str->Split(s_aVectorSeparator, StringSplitOptions::None);
		CultureInfo^ invariantCulture = CultureInfo::InvariantCulture;

		if (values->Length > 3)
		{
			bool parsing1Succeeded = false;
			bool parsing2Succeeded = false;

			float x = 0.0F;
			float y = 0.0F;

			// Parsing
			if (float::TryParse(values[1], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, x))
				parsing1Succeeded = true;
			if (float::TryParse(values[3], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, y))
				parsing2Succeeded = true;

			if (parsing1Succeeded && parsing2Succeeded)
				return Vector2(x, y);
		}

		return defaultValue;
	}
	bool SettingsFile::SetVector2(String^ section, String^ key, Vector2 value)
	{
		return SettingsFile::SetValue(section, key, String::Format("X:{0}:Y:{1}",
			value.X.ToString(s_cInvariantCulture),
			value.Y.ToString(s_cInvariantCulture)));
	}
#pragma endregion

#pragma region Vector3
	Vector3 SettingsFile::GetVector3(String^ section, String^ key, Vector3 defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		array<String^>^ values = str->Split(s_aVectorSeparator, StringSplitOptions::None);

		if (values->Length > 5)
		{
			bool parsing1Succeeded = false;
			bool parsing2Succeeded = false;
			bool parsing3Succeeded = false;

			float x = 0.0F;
			float y = 0.0F;
			float z = 0.0F;

			// Parsing
			if (float::TryParse(values[1], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, x))
				parsing1Succeeded = true;
			if (float::TryParse(values[3], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, y))
				parsing2Succeeded = true;
			if (float::TryParse(values[5], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, z))
				parsing3Succeeded = true;

			if (parsing1Succeeded && parsing2Succeeded && parsing3Succeeded)
				return Vector3(x, y, z);
		}

		return defaultValue;
	}
	bool SettingsFile::SetVector3(String^ section, String^ key, Vector3 value)
	{
		return SettingsFile::SetValue(section, key, String::Format("X:{0}:Y:{1}:Z:{2}",
			value.X.ToString(s_cInvariantCulture),
			value.Y.ToString(s_cInvariantCulture),
			value.Z.ToString(s_cInvariantCulture)));
	}
#pragma endregion

#pragma region Vector4
	Vector4 SettingsFile::GetVector4(String^ section, String^ key, Vector4 defaultValue)
	{
		String^ str = GetValue(section, key, "");
		if (String::IsNullOrWhiteSpace(str))
			return defaultValue;

		array<String^>^ values = str->Split(s_aVectorSeparator, StringSplitOptions::None);

		if (values->Length > 7)
		{
			bool parsing1Succeeded = false;
			bool parsing2Succeeded = false;
			bool parsing3Succeeded = false;
			bool parsing4Succeeded = false;

			float x = 0.0F;
			float y = 0.0F;
			float z = 0.0F;
			float w = 0.0F;

			// Parsing
			if (float::TryParse(values[1], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, x))
				parsing1Succeeded = true;
			if (float::TryParse(values[3], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, y))
				parsing2Succeeded = true;
			if (float::TryParse(values[5], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, z))
				parsing3Succeeded = true;
			if (float::TryParse(values[7], NumberStyles::Float | NumberStyles::AllowThousands, CultureInfo::InvariantCulture, w))
				parsing4Succeeded = true;

			if (parsing1Succeeded && parsing2Succeeded && parsing3Succeeded && parsing4Succeeded)
				return Vector4(x, y, z, w);
		}

		return defaultValue;
	}
	bool SettingsFile::SetVector4(String^ section, String^ key, Vector4 value)
	{
		return SettingsFile::SetValue(section, key, String::Format("X:{0}:Y:{1}:Z:{2}:W:{3}",
			value.X.ToString(s_cInvariantCulture),
			value.Y.ToString(s_cInvariantCulture),
			value.Z.ToString(s_cInvariantCulture),
			value.W.ToString(s_cInvariantCulture)));
	}
#pragma endregion

	String^ SettingsFile::BuildAndReturnSettingsFileContent()
	{
		List<String^>^ listBuilder = gcnew List<String^>();
		StringBuilder^ strBuilder = gcnew StringBuilder();

		// Add section keys and values
		for each (KeyValuePair<String^, IniSectionValue^> entry in m_dSections)
		{

			// Add section if not $Default section
			if (entry.Key != "$Default")
				listBuilder->Add(String::Format("[{0}]", entry.Key));

			// Add values
			if (entry.Value)
			{
				for each (KeyValuePair<String^, String^> sectionEntry in entry.Value->Values)
				{
					listBuilder->Add(String::Format("{0}={1}", sectionEntry.Key, sectionEntry.Value));
				}
			}

		}

		// Insert any comments or whitelines that where present before so we don't loose them
		for (int i = 0; i < m_dComments->Count; i++)
		{
			// The original line can be beyond the end by now: merged duplicates and unreadable lines are not written back
			IniInsertValue^ value = m_dComments[i];
			listBuilder->Insert(Math::Min(value->AtLine, listBuilder->Count), value->StringToInsert);
		}

		// Insert any late inserts
		for (int i = 0; i < m_dLateInserts->Count; i++)
		{
			IniInsertValue^ value = m_dLateInserts[i];
			listBuilder->Insert(Math::Min(value->AtLine, listBuilder->Count), value->StringToInsert);
		}

		// Start building the final string
		for (int i = 0; i < listBuilder->Count; i++)
			strBuilder->AppendLine(listBuilder[i]);

		return strBuilder->ToString();
	}

	String^ SettingsFile::ToString()
	{
		return BuildAndReturnSettingsFileContent();
	}

}