using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Text;

namespace RhymeMaker
{
    public class SimpleRhymeDictionary
    {
        private Dictionary<string, List<string>> _wordsByEnding;
        private HashSet<string> _allWords;

        public int WordCount => _allWords.Count;

        public SimpleRhymeDictionary()
        {
            _wordsByEnding = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            _allWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public int LoadFromFile(string filePath)
        {
            int loadedCount = 0;
            
            try
            {
                Debug.WriteLine($"Загрузка из: {filePath}");
                
                // Пробуем разные кодировки
                string[] allLines;
                
                if (File.Exists(filePath))
                {
                    // Сначала пробуем UTF-8
                    try
                    {
                        allLines = File.ReadAllLines(filePath, Encoding.UTF8);
                        Debug.WriteLine("Используем кодировку: UTF-8");
                    }
                    catch
                    {
                        // Если UTF-8 не работает, пробуем Windows-1251
                        allLines = File.ReadAllLines(filePath, Encoding.GetEncoding(1251));
                        Debug.WriteLine("Используем кодировку: Windows-1251");
                    }
                }
                else
                {
                    Debug.WriteLine("Файл не найден!");
                    return 0;
                }

                Debug.WriteLine($"Строк в файле: {allLines.Length}");

                foreach (var line in allLines)
                {
                    var word = line.Trim();
                    
                    // Пропускаем комментарии и короткие слова
                    if (string.IsNullOrEmpty(word) || 
                        word.StartsWith("#") ||
                        word.StartsWith("-") ||
                        word.Length < 3)
                    {
                        continue;
                    }

                    AddWord(word);
                    loadedCount++;
                }

                Debug.WriteLine($"УСПЕХ: Загружено {loadedCount} слов");
                Debug.WriteLine($"Создано окончаний: {_wordsByEnding.Count}");
                
                return loadedCount;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ОШИБКА ЗАГРУЗКИ: {ex.Message}");
                return 0;
            }
        }

        public void AddWord(string word)
        {
            if (string.IsNullOrEmpty(word) || word.Length < 2)
                return;

            var cleanWord = word.ToLower();
            _allWords.Add(cleanWord);
            
            for (int length = 2; length <= Math.Min(4, cleanWord.Length); length++)
            {
                var ending = cleanWord.Substring(cleanWord.Length - length);
                
                if (!_wordsByEnding.ContainsKey(ending))
                    _wordsByEnding[ending] = new List<string>();
                
                if (!_wordsByEnding[ending].Contains(cleanWord))
                    _wordsByEnding[ending].Add(cleanWord);
            }
        }

        public List<string> FindRhymes(string word, int rhymeLength = 3)
        {
            if (string.IsNullOrEmpty(word))
                return new List<string>();

            var cleanWord = word.ToLower();
            

            for (int length = rhymeLength; length >= 2; length--)
            {
                if (cleanWord.Length < length)
                    continue;

                var ending = cleanWord.Substring(cleanWord.Length - length);
                
                if (_wordsByEnding.TryGetValue(ending, out var words))
                {
                    var result = words.Where(w => w != cleanWord).ToList();
                    if (result.Count > 0)
                        return result;
                }
            }

            return new List<string>();
        }
    }
}