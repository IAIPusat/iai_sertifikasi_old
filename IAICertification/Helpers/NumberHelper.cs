using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IAICertification.Helpers
{
    public class NumberHelper
    {
        public static string[] numText = new string[] { "", "satu", "dua", "tiga",
            "empat", "lima", "enam", "tujuh", "delapan", "sembilan", "sepuluh", "sebelas" };

        public static string[] dates = new string[] {
           "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth",
           "Eleventh", "Twelfth", "Thirteenth", "Fourteenth", "Fifteenth", "Sixteenth", "Seventeenth", "Eighteenth", "Nineteenth", "Twentieth",
           "Twenty First", "Twenty Second", "Twenty Third", "Twenty Fourth", "Twenty Fifth", "Twenty Sixth", "Twenty Seventh", "Twenty Eighth", "Twenty Ninth", "Thirtieth",
           "Thirty First"
        };

        public static string ToText(int num)
        {
            if (num < 0) num *= -1;

            string temp = "";
            if (num < 12)
            {
                temp = " " + numText[num];
            }
            else if (num < 20)
            {
                temp = ToText(num - 10) + " belas";
            }
            else if (num < 100)
            {
                temp = ToText(num / 10) + " puluh" + ToText(num % 10);
            }
            else if (num < 200)
            {
                temp = " seratus" + ToText(num - 100);
            }
            else if (num < 1000)
            {
                temp = ToText(num / 100) + " ratus" + ToText(num % 100);
            }
            else if (num < 2000)
            {
                temp = " seribu" + ToText(num - 1000);
            }
            else if (num < 1000000)
            {
                temp = ToText(num / 1000) + " ribu" + ToText(num % 1000);
            }
            else if (num < 1000000000)
            {
                temp = ToText(num / 1000000) + " juta" + ToText(num % 1000000);
            }
            return temp;
        }

        public static string ToMonth(int num)
        {
            string[] monthName = new string[] { "", "Januari", "Februari", "Maret", "April",
                "Mei", "Juni", "Juli", "Agustus", "September", "Oktober", "November", "Desember" };

            return monthName[num];
        }

        public static string ToDateWordsEng(int date)
        {
            return dates[date - 1];
        }

        public static string ToMonthEng(int num)
        {
            string[] monthName = new string[] { "", "January", "February", "March", "April",
                "May", "June", "July", "August", "September", "October", "November", "Desember" };

            return monthName[num];
        }

        public static string ToTextEng(int number)
        {
            if (number == 0) return "Zero";
            string and = "and ";
            if (number == -2147483648) return "Minus Two Billion One Hundred and Forty Seven Million Four Hundred and " +
                    "Eighty Three Thousand and Six Hundred and Forty Eight";
            int[] num = new int[4];
            int first = 0;
            int u, h, t;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (number < 0)
            {
                sb.Append("Minus ");
                number = -number;
            }
            string[] words0 = { "", "One ", "Two ", "Three ", "Four ", "Five ", "Six ", "Seven ", "Eight ", "Nine " };
            string[] words1 = { "Ten ", "Eleven ", "Twelve ", "Thirteen ", "Fourteen ", "Fifteen ", "Sixteen ", "Seventeen ", "Eighteen ", "Nineteen " };
            string[] words2 = { "Twenty ", "Thirty ", "Forty ", "Fifty ", "Sixty ", "Seventy ", "Eighty ", "Ninety " };
            string[] words3 = { "Thousand ", "Million ", "Billion " };
            num[0] = number % 1000;
            num[1] = number / 1000;
            num[2] = number / 1000000;
            num[1] = num[1] - 1000 * num[2];
            num[3] = number / 1000000000;
            num[2] = num[2] - 1000 * num[3];
            for (int i = 3; i > 0; i--)
            {
                if (num[i] != 0)
                {
                    first = i;
                    break;
                }
            }
            for (int i = first; i >= 0; i--)
            {
                if (num[i] == 0) continue;
                u = num[i] % 10;
                t = num[i] / 10;
                h = num[i] / 100;
                t = t - 10 * h;
                if (h > 0) sb.Append(words0[h] + "Hundred ");
                if (u > 0 || t > 0)
                {
                    if (h > 0 || i < first) sb.Append(and);
                    if (t == 0)
                        sb.Append(words0[u]);
                    else if (t == 1)
                        sb.Append(words1[u]);
                    else
                        sb.Append(words2[t - 2] + words0[u]);
                }
                if (i != 0) sb.Append(words3[i - 1]);
            }
            return sb.ToString().TrimEnd();
        }
    }
}