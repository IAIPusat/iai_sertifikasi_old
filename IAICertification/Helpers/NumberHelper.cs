using System.Text;

namespace IAICertification.Helpers
{

	public class NumberHelper
	{
		public static string[] numText = new string[12]
		{
		"", "Satu", "Dua", "Tiga", "Empat", "Lima", "Enam", "Tujuh", "Delapan", "Sembilan",
		"Sepuluh", "Sebelas"
		};

		public static string[] dates = new string[31]
		{
		"First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Ninth", "Tenth",
		"Eleventh", "Twelfth", "Thirteenth", "Fourteenth", "Fifteenth", "Sixteenth", "Seventeenth", "Eighteenth", "Nineteenth", "Twentieth",
		"Twenty First", "Twenty Second", "Twenty Third", "Twenty Fourth", "Twenty Fifth", "Twenty Sixth", "Twenty Seventh", "Twenty Eighth", "Twenty Ninth", "Thirtieth",
		"Thirty First"
		};

		public static string ToText(int num)
		{
			if (num < 0)
			{
				num *= -1;
			}
			string temp = "";
			if (num < 12)
			{
				temp = " " + numText[num];
			}
			else if (num < 20)
			{
				temp = ToText(num - 10) + " Belas";
			}
			else if (num < 100)
			{
				temp = ToText(num / 10) + " Puluh" + ToText(num % 10);
			}
			else if (num < 200)
			{
				temp = " Seratus" + ToText(num - 100);
			}
			else if (num < 1000)
			{
				temp = ToText(num / 100) + " Ratus" + ToText(num % 100);
			}
			else if (num < 2000)
			{
				temp = " Seribu" + ToText(num - 1000);
			}
			else if (num < 1000000)
			{
				temp = ToText(num / 1000) + " Ribu" + ToText(num % 1000);
			}
			else if (num < 1000000000)
			{
				temp = ToText(num / 1000000) + " Juta" + ToText(num % 1000000);
			}
			return temp;
		}

		public static string ToMonth(int num)
		{
			string[] monthName = new string[13]
			{
			"", "Januari", "Februari", "Maret", "April", "Mei", "Juni", "Juli", "Agustus", "September",
			"Oktober", "November", "Desember"
			};
			return monthName[num];
		}

		public static string ToDateWordsEng(int date)
		{
			return dates[date - 1];
		}

		public static string ToMonthEng(int num)
		{
			string[] monthName = new string[13]
			{
			"", "January", "February", "March", "April", "May", "June", "July", "August", "September",
			"October", "November", "Desember"
			};
			return monthName[num];
		}

		public static string ToTextEng(int number)
		{
			if (number == 0)
			{
				return "Zero";
			}
			string and = "and ";
			if (number == int.MinValue)
			{
				return "Minus Two Billion One Hundred and Forty Seven Million Four Hundred and Eighty Three Thousand and Six Hundred and Forty Eight";
			}
			int[] num = new int[4];
			int first = 0;
			StringBuilder sb = new StringBuilder();
			if (number < 0)
			{
				sb.Append("Minus ");
				number = -number;
			}
			string[] words0 = new string[10] { "", "One ", "Two ", "Three ", "Four ", "Five ", "Six ", "Seven ", "Eight ", "Nine " };
			string[] words1 = new string[10] { "Ten ", "Eleven ", "Twelve ", "Thirteen ", "Fourteen ", "Fifteen ", "Sixteen ", "Seventeen ", "Eighteen ", "Nineteen " };
			string[] words2 = new string[8] { "Twenty ", "Thirty ", "Forty ", "Fifty ", "Sixty ", "Seventy ", "Eighty ", "Ninety " };
			string[] words3 = new string[3] { "Thousand ", "Million ", "Billion " };
			num[0] = number % 1000;
			num[1] = number / 1000;
			num[2] = number / 1000000;
			num[1] -= 1000 * num[2];
			num[3] = number / 1000000000;
			num[2] -= 1000 * num[3];
			for (int j = 3; j > 0; j--)
			{
				if (num[j] != 0)
				{
					first = j;
					break;
				}
			}
			for (int i = first; i >= 0; i--)
			{
				if (num[i] != 0)
				{
					int u = num[i] % 10;
					int t = num[i] / 10;
					int h = num[i] / 100;
					t -= 10 * h;
					if (h > 0)
					{
						sb.Append(words0[h] + "Hundred ");
					}
					if (u > 0 || t > 0)
					{
						if (h > 0 || i < first)
						{
							sb.Append(and);
						}
						switch (t)
						{
							case 0:
								sb.Append(words0[u]);
								break;
							case 1:
								sb.Append(words1[u]);
								break;
							default:
								sb.Append(words2[t - 2] + words0[u]);
								break;
						}
					}
					if (i != 0)
					{
						sb.Append(words3[i - 1]);
					}
				}
			}
			return sb.ToString().TrimEnd();
		}
	}
}