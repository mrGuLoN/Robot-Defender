using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace NANDEEE_753.Editor.LutImporter
{
    public static class CubeParser
    {
        private static readonly char[] Separators = { ' ', '\t' };

        private static LutData _lut;

        public static LutData Parse(string filePath)
        {
            _lut = new LutData();

            string[] lines = File.ReadAllLines(filePath);
            int index = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string trimmedLine = lines[i].Trim();

                if (trimmedLine.Length < 1) continue;
                if (trimmedLine.StartsWith("#")) continue;

                HandleLine(trimmedLine, ref index, i + 1);
            }

            return _lut;
        }

        private static float ParseFloat(string s)
            => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        private static void HandleLine(string trimmedLine, ref int index, int lineNumber)
        {
            string[] tokens = trimmedLine.Split(Separators, StringSplitOptions.RemoveEmptyEntries);

            if (tokens.Length == 0) return;

            switch (tokens[0])
            {
                case "TITLE":
                    _lut.title = trimmedLine.Substring("TITLE".Length).Trim();
                    break;

                case "LUT_1D_SIZE":
                    _lut.size = int.Parse(tokens[1], CultureInfo.InvariantCulture);
                    _lut.type = "1D";
                    _lut.data = new Color[_lut.size];
                    break;

                case "LUT_3D_SIZE":
                    _lut.size = int.Parse(tokens[1], CultureInfo.InvariantCulture);
                    _lut.type = "3D";
                    _lut.data = new Color[_lut.size * _lut.size * _lut.size];
                    break;

                case "LUT_1D_INPUT_RANGE":
                case "LUT_3D_INPUT_RANGE":
                    _lut.inputRangeMin = ParseFloat(tokens[1]);
                    _lut.inputRangeMax = ParseFloat(tokens[2]);
                    break;

                case "DOMAIN_MIN":
                case "DOMAIN_MAX":
                {
                    _lut.usesDomainMinMax = true;
                    float r = ParseFloat(tokens[1]);
                    float g = ParseFloat(tokens[2]);
                    float b = ParseFloat(tokens[3]);
                    if (tokens[0] == "DOMAIN_MIN") _lut.domainMin = new Vector3(r, g, b);
                    else                           _lut.domainMax = new Vector3(r, g, b);
                    break;
                }

                default:
                    try
                    {
                        float r = ParseFloat(tokens[0]);
                        float g = ParseFloat(tokens[1]);
                        float b = ParseFloat(tokens[2]);

                        if (_lut.data != null && index < _lut.data.Length)
                            _lut.data[index++] = new Color(r, g, b);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Failed to parse LUT data at line {lineNumber}: '{trimmedLine}' — {e.Message}");
                        throw;
                    }
                    break;
            }
        }
    }
}