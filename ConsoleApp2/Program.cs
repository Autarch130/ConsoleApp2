using System;
using System.Collections.Generic;
using System.Threading;

namespace SmartHomeSimulator
{
    public interface IState
    {
        void TurnOn(Heater heater);
        void TurnOff(Heater heater);
        void Heat(Heater heater);
        string GetStateName();
    }

    public class OffState : IState
    {
        public void TurnOn(Heater heater)
        {
            heater.SetState(new StandbyState());
            heater.Notify($"Обогреватель включен. Переход в режим ОЖИДАНИЯ");
        }

        public void TurnOff(Heater heater)
        {
            heater.Notify("Обогреватель уже выключен");
        }

        public void Heat(Heater heater)
        {
            heater.Notify("Невозможно нагревать: обогреватель выключен. Сначала включите устройство");
        }

        public string GetStateName() => "ВЫКЛЮЧЕН";
    }

    public class StandbyState : IState
    {
        public void TurnOn(Heater heater)
        {
            heater.Notify("Обогреватель уже в режиме ожидания");
        }

        public void TurnOff(Heater heater)
        {
            heater.SetState(new OffState());
            heater.Notify("Обогреватель выключен");
        }

        public void Heat(Heater heater)
        {
            heater.SetState(new HeatingState());
            heater.Notify("Переход в режим НАГРЕВА");
        }

        public string GetStateName() => "ОЖИДАНИЕ";
    }

    public class HeatingState : IState
    {
        private const int MaxTemperature = 80;
        private const int HeatingRate = 10;

        public void TurnOn(Heater heater)
        {
            heater.Notify("Уже в режиме нагрева");
        }

        public void TurnOff(Heater heater)
        {
            heater.SetState(new OffState());
            heater.Notify("Нагрев прерван. Обогреватель выключен");
        }

        public void Heat(Heater heater)
        {
            int newTemp = heater.CurrentTemperature + HeatingRate;
            heater.SetTemperature(newTemp);

            heater.Notify($"Нагрев... Текущая температура: {heater.CurrentTemperature}°C");

            if (heater.CurrentTemperature >= MaxTemperature)
            {
                heater.SetState(new StandbyState());
                heater.Notify($"Достигнут лимит {MaxTemperature}°C. Переход в режим ОЖИДАНИЯ");
            }
        }

        public string GetStateName() => "НАГРЕВ";
    }

    public interface IObserver
    {
        void Update(string message, Heater heater);
    }

    public interface ISubject
    {
        void Attach(IObserver observer);
        void Detach(IObserver observer);
        void Notify(string message);
    }

    public class Heater : ISubject
    {
        private IState _currentState;
        private int _currentTemperature;
        private List<IObserver> _observers;

        public int CurrentTemperature
        {
            get => _currentTemperature;
            private set
            {
                _currentTemperature = value;
                Notify($"Температура обновлена: {_currentTemperature}°C");
            }
        }

        public Heater()
        {
            _currentState = new OffState();
            _currentTemperature = 20;
            _observers = new List<IObserver>();
        }

        public void SetState(IState state)
        {
            _currentState = state;
            Notify($"Состояние изменено: {_currentState.GetStateName()}");
        }

        public void TurnOn() => _currentState.TurnOn(this);
        public void TurnOff() => _currentState.TurnOff(this);
        public void Heat() => _currentState.Heat(this);

        public void SetTemperature(int temperature)
        {
            CurrentTemperature = temperature;
        }

        public void Attach(IObserver observer)
        {
            _observers.Add(observer);
            Notify($"Подключен новый наблюдатель: {observer.GetType().Name}");
        }

        public void Detach(IObserver observer)
        {
            _observers.Remove(observer);
            Notify($"Отключен наблюдатель: {observer.GetType().Name}");
        }

        public void Notify(string message)
        {
            foreach (var observer in _observers)
            {
                observer.Update(message, this);
            }
        }

        public void ShowStatus()
        {
            Console.WriteLine($"\n--- СТАТУС ОБОГРЕВАТЕЛЯ ---");
            Console.WriteLine($"Состояние: {_currentState.GetStateName()}");
            Console.WriteLine($"Температура: {_currentTemperature}°C");
            Console.WriteLine($"Кол-во наблюдателей: {_observers.Count}");
            Console.WriteLine("----------------------------\n");
        }
    }

    public class ConsoleLogger : IObserver
    {
        private string _name;

        public ConsoleLogger(string name)
        {
            _name = name;
        }

        public void Update(string message, Heater heater)
        {
            Console.WriteLine($"[{_name} | {DateTime.Now:HH:mm:ss}] {message}");
        }
    }

    public class SecuritySystem : IObserver
    {
        public void Update(string message, Heater heater)
        {
            if (heater.CurrentTemperature >= 80 && message.Contains("температура"))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[СИСТЕМА БЕЗОПАСНОСТИ] ВНИМАНИЕ! Температура достигла {heater.CurrentTemperature}°C!");
                Console.ResetColor();
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.Title = "Умный обогреватель";

            Heater heater = new Heater();
            ConsoleLogger logger = new ConsoleLogger("Logger");
            SecuritySystem security = new SecuritySystem();

            heater.Attach(logger);
            heater.Attach(security);

            bool running = true;
            while (running)
            {
                Console.WriteLine("\n1 - Включить  2 - Выключить  3 - Нагревать  4 - Статус  0 - Выход");
                Console.Write("Выбор: ");
                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1": heater.TurnOn(); break;
                    case "2": heater.TurnOff(); break;
                    case "3": heater.Heat(); break;
                    case "4": heater.ShowStatus(); break;
                    case "0": running = false; break;
                    default: Console.WriteLine("Неизвестная команда"); break;
                }

                Thread.Sleep(300);
            }
        }
    }
}