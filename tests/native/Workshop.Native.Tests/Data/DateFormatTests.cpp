#include "pch.h"

#include "../../../../src/native/Workshop.NativeData/AdoConnectionFactory.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;
using wsa::nativedata::FormatCanonicalProofRow;

namespace Workshop
{
namespace Native
{
namespace Data
{

TEST_CLASS(DateFormatTests)
{
public:
    static DECIMAL Amount(unsigned long long scaled, BYTE scale)
    {
        DECIMAL value = {};
        value.scale = scale;
        value.Lo64 = scaled;
        return value;
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(FormatCanonicalProofRow_BoundaryDates_AreDateOnly)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC5")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(FormatCanonicalProofRow_BoundaryDates_AreDateOnly)
    {
        // VT_DATE values of 0001-01-01, 2026-01-01, 2026-12-31 and 9999-12-31; the last one also late in the day.
        const struct
        {
            DATE created;
            const wchar_t* text;
        } cases[] = {
            {-693593.0, L"0001-01-01"},
            {46023.0, L"2026-01-01"},
            {46387.0, L"2026-12-31"},
            {2958465.0, L"9999-12-31"},
            {2958465.99999, L"9999-12-31"},
        };

        for (const auto& item : cases)
        {
            const std::wstring line = FormatCanonicalProofRow(1, L"ALDER", Amount(1250, 2), item.created);

            const std::wstring expected = std::wstring(L"WSA-PROOF|1|ALDER|12.50|") + item.text;
            Assert::AreEqual(expected.c_str(), line.c_str(), L"RED: canonical line must be date-only");
        }
    }

    BEGIN_TEST_METHOD_ATTRIBUTE(FormatCanonicalProofRow_AmountSignAndScale_AreExact)
        TEST_METHOD_ATTRIBUTE(L"TestCategory", L"Unit")
        TEST_METHOD_ATTRIBUTE(L"Scenario", L"US2-AC3")
    END_TEST_METHOD_ATTRIBUTE()
    TEST_METHOD(FormatCanonicalProofRow_AmountSignAndScale_AreExact)
    {
        DECIMAL negative = Amount(5, 2);
        negative.sign = DECIMAL_NEG;

        Assert::AreEqual(L"WSA-PROOF|1|ALDER|-0.05|2026-01-01", FormatCanonicalProofRow(1, L"ALDER", negative, 46023.0).c_str(), L"RED: leading zero and sign");
        Assert::AreEqual(L"WSA-PROOF|1|ALDER|9999999999.99|2026-01-01", FormatCanonicalProofRow(1, L"ALDER", Amount(999999999999ULL, 2), 46023.0).c_str(), L"RED: numeric(12,2) maximum");
        Assert::IsTrue(FormatCanonicalProofRow(1, L"ALDER", Amount(125, 1), 46023.0).empty(), L"an amount without scale 2 gives no line");
    }
};

}
}
}
