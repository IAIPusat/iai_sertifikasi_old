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
    }
}