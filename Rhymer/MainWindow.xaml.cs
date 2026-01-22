using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Diagnostics;

namespace RhymeMaker
{
    public partial class MainWindow : Window
    {
        private SimpleRhymeDictionary _dictionary;
        private Random _random;

        public MainWindow()
        {
            InitializeComponent();
            _random = new Random();
            GenerateButton.IsEnabled = false;
            
            LoadDictionary();
        }

        private void LoadDictionary()
        {
            try
            {
                StatusText.Text = "Загрузка словаря...";
        
                _dictionary = new SimpleRhymeDictionary();
        
                string filePath = "russian_rhymes.txt";
                if (!File.Exists(filePath))
                {
                    filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "russian_rhymes.txt");
                }

                if (!File.Exists(filePath))
                {
                    StatusText.Text = "Создаю встроенный словарь...";
                    CreateBuiltInDictionary();
                    return;
                }

                Debug.WriteLine($"Пытаемся загрузить: {filePath}");
                int loadedWords = _dictionary.LoadFromFile(filePath);
        
                StatusText.Text = $"Загружено {loadedWords} слов";
                GenerateButton.IsEnabled = true;

            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка загрузки";
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateBuiltInDictionary()
        {
            var builtInWords = new[]
            {
                "красные", "ясные", "страстные", "прекрасные", "ужасные",
                "синие", "голубые", "любые", "грубые", "чудные",
                "милый", "любимый", "нежный", "прилежный", "бережный",
                "весной", "зимой", "порой", "судьбой", "мечтой",
                "сады", "цветы", "кусты", "листы", "мосты",
                "поют", "даруют", "целуют", "тоскуют", "воркуют",
                "сладкий", "ладный", "складный", "отрадный", "прохладный"
            };

            foreach (var word in builtInWords)
            {
                _dictionary.AddWord(word);
            }

            StatusText.Text = $"Создан встроенный словарь: {builtInWords.Length} слов";
            GenerateButton.IsEnabled = true;
        }

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            if (_dictionary == null || _dictionary.WordCount == 0)
            {
                MessageBox.Show("Словарь не загружен!", "Ошибка", 
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var originalText = InputTextBox.Text;
                if (string.IsNullOrWhiteSpace(originalText))
                {
                    MessageBox.Show("Введите стихотворение!", "Внимание", 
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                StatusText.Text = "Генерация рифм...";
                
                var result = GenerateRhymes(originalText);
                
                OutputTextBox.Text = result;
                StatusText.Text = "Готово!";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка генерации";
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", 
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GenerateRhymes(string text)
        {
            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var resultLines = new List<string>();
            var rhymeLength = (int)RhymeStrengthSlider.Value;
            var replaceAllWords = ReplaceAllWordsCheckBox.IsChecked ?? false;
            var keepShortWords = KeepShortWordsCheckBox.IsChecked ?? true;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    resultLines.Add("");
                    continue;
                }

                
                var parts = SplitLineIntoParts(line);
                
                if (replaceAllWords)
                {
                    
                    for (int i = 0; i < parts.Count; i++)
                    {
                        if (parts[i].IsWord)
                        {
                            parts[i] = ReplaceWordPart(parts[i], rhymeLength, keepShortWords);
                        }
                    }
                }
                else
                {
                    
                    var lastWordIndex = -1;
                    for (int i = parts.Count - 1; i >= 0; i--)
                    {
                        if (parts[i].IsWord)
                        {
                            lastWordIndex = i;
                            break;
                        }
                    }

                    if (lastWordIndex >= 0)
                    {
                        parts[lastWordIndex] = ReplaceWordPart(parts[lastWordIndex], rhymeLength, keepShortWords);
                    }
                }

                
                resultLines.Add(string.Join("", parts.Select(p => p.Text)));
            }

            return string.Join(Environment.NewLine, resultLines);
        }

        private List<TextPart> SplitLineIntoParts(string line)
        {
            var parts = new List<TextPart>();
            var matches = Regex.Matches(line, @"(\s+)|([\wа-яё-]+)|([^\wа-яё\s]+)");

            foreach (Match match in matches)
            {
                if (match.Groups[1].Success) // пробелы
                {
                    parts.Add(new TextPart { Text = match.Groups[1].Value, IsWord = false });
                }
                else if (match.Groups[2].Success) // слова
                {
                    parts.Add(new TextPart { Text = match.Groups[2].Value, IsWord = true });
                }
                else if (match.Groups[3].Success) // пунктуация
                {
                    parts.Add(new TextPart { Text = match.Groups[3].Value, IsWord = false });
                }
            }

            return parts;
        }

        private TextPart ReplaceWordPart(TextPart wordPart, int rhymeLength, bool keepShortWords)
        {
            var word = wordPart.Text;

            
            if (keepShortWords && word.Length < 4)
                return wordPart;

            
            if (word.StartsWith("-"))
                return wordPart;

            var cleanWord = word.ToLower();
            
            var rhymingWords = _dictionary.FindRhymes(cleanWord, rhymeLength);
            
            if (rhymingWords.Count > 0)
            {
                string newWord;
                do
                {
                    newWord = rhymingWords[_random.Next(rhymingWords.Count)];
                } 
                while (newWord == cleanWord && rhymingWords.Count > 1);
                
                if (char.IsUpper(word[0]))
                {
                    newWord = char.ToUpper(newWord[0]) + newWord.Substring(1);
                }

                return new TextPart { Text = newWord, IsWord = true };
            }

            return wordPart;
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            InputTextBox.Clear();
            OutputTextBox.Clear();
            StatusText.Text = $"Готов. Слов: {_dictionary?.WordCount ?? 0}";
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            if (_dictionary == null)
            {
                MessageBox.Show("Словарь не загружен!", "Ошибка", 
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = $"СЛОВАРЬ: {_dictionary.WordCount} слов\n\n";
            result += "ТЕСТ РИФМ:\n";

            var testWords = new[] { "красные", "синие", "милый", "весной", "сады", "поют" };
            
            foreach (var word in testWords)
            {
                var rhymes = _dictionary.FindRhymes(word, 3);
                result += $"\n'{word}': {rhymes.Count} рифм\n";
                if (rhymes.Count > 0)
                {
                    result += $"   {string.Join(", ", rhymes.Take(5))}\n";
                }
                else
                {
                    result += "   рифмы не найдены\n";
                }
            }

            OutputTextBox.Text = result;
            StatusText.Text = "Тест завершен";
        }
    }

    public class TextPart
    {
        public string Text { get; set; }
        public bool IsWord { get; set; }
    }
}