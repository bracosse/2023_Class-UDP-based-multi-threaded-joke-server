using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Jokeserver
{
    class Program
    {
        static UdpClient udpServer;  
        static Queue<(string joke, string comedian)> jokeBuffer;
        static int BUFFER_SIZE;
        static int NUM_COMEDIANS;
        static int SOPHISTICATION;
        static string[] COMEDIAN_NAMES;
        static HashSet<string> selectedJokes = new HashSet<string>(); 
        static object jokeLock = new object(); 
        static AutoResetEvent bufferSlotAvailable = new AutoResetEvent(true); //mutex method
        static List<string> allJokes = new List<string>();
        static string lastJoke = string.Empty;
        static HashSet<string> usedJokes = new HashSet<string>();

        static void Main(string[] args)
        {
            BUFFER_SIZE = 10;
            NUM_COMEDIANS = 3;
            SOPHISTICATION = 3;

            COMEDIAN_NAMES = new string[NUM_COMEDIANS];
            for (int i = 0; i < NUM_COMEDIANS; i++)
            {
                COMEDIAN_NAMES[i] = "Comedian " + (i + 1);
            }

            jokeBuffer = new Queue<(string, string)>(BUFFER_SIZE); 

            udpServer = new UdpClient(5555); 
            Console.WriteLine("it worked, don't touch it");

            for (int i = 0; i < NUM_COMEDIANS; i++) 
            {
                int myjoke = i;
                Thread comedianThread = new Thread(() => Comedian(COMEDIAN_NAMES[myjoke]));
                comedianThread.Start();
            }

            while (true) 
            {
                IPEndPoint clientEndPoint = new IPEndPoint(IPAddress.Any, 0);
                byte[] requestBytes = udpServer.Receive(ref clientEndPoint);
                string request = Encoding.UTF8.GetString(requestBytes);

                string response = HandleClientRequest(request);
                byte[] responseBytes = Encoding.UTF8.GetBytes(response);
                udpServer.Send(responseBytes, responseBytes.Length, clientEndPoint);
            }
        }

        static void Comedian(string name)
        {
            Random rnd = new Random();
            string[] jokes = {
                "a: Why don't scientists trust atoms? Because they make up everything!",
                "b: Why did the scarecrow win an award? Because he was outstanding in his field!",
                "c: Parallel lines have so much in common. It’s a shame they’ll never meet.",
                "d: I'm reading a book on anti-gravity. It's impossible to put down!",
                "e: What did one ocean say to the other ocean? Nothing, they just waved.",
                "f: I told my wife she was drawing her eyebrows too high. She looked surprised!",
                "g: Why don't skeletons fight each other? They don't have the guts!",
                "h: Why did the math book look sad? Because it had too many problems.",
                "i: Did you hear about the mathematician who’s afraid of negative numbers? He’ll stop at nothing to avoid them.",
                "j: Why did the coffee file a police report? It got mugged.",
                "k: Why don't eggs tell jokes? Because they'd crack each other up!",
                "l: I'm on a seafood diet. I see food and I eat it.",
                "m: Why don't scientists trust atoms? Because they make up everything!",
                "n: Why couldn't the bicycle stand up by itself? It was two-tired!",
                "o: I'm reading a book on the history of glue. I just can't seem to put it down.",
                "p: I'm terrified of elevators, so I'm going to start taking steps to avoid them.",
                "q: I'm reading a book on anti-gravity. It's impossible to put down!",
                "r: Why don't scientists trust atoms? Because they make up everything!",
                "s: Why did the golfer bring two pairs of pants? In case he got a hole in one!",
                "t: Why don't skeletons fight each other? They don't have the guts!",
                "u: I'm on a seafood diet. I see food and I eat it.",
                "v: What's orange and sounds like a parrot? A carrot!",
                "w: I told my wife she was drawing her eyebrows too high. She looked surprised!",
                "x: Why don't eggs tell jokes? Because they'd crack each other up!",
                "y: Why did the coffee file a police report? It got mugged.",
                "z: ahyawa"
            };

            while (true)
            {
                string joke;

                lock (jokeLock)
                {
                    if (selectedJokes.Count == jokes.Length)
                    {
                        Console.WriteLine("All jokes have been used. Comedians are working on finding new jokes... come back later.");
                        PrintJokeBuffer();
                        Console.WriteLine("Buffer count: " + jokeBuffer.Count);
                        Thread.Sleep(1000 * SOPHISTICATION);
                        continue;
                    }

                    do //copyright loop for comedians
                    {
                        joke = jokes[rnd.Next(jokes.Length)];
                    } while (selectedJokes.Contains(joke) || usedJokes.Contains(joke));

                    selectedJokes.Add(joke);
                    allJokes.Add(joke);
                    lastJoke = joke;
                }

                Console.WriteLine(name + " generated joke: " + joke);

                bufferSlotAvailable.WaitOne();

                lock (jokeBuffer)
                {
                    if (jokeBuffer.Count < BUFFER_SIZE)
                    {
                        jokeBuffer.Enqueue((joke, name));
                        Console.WriteLine("Buffer count: " + jokeBuffer.Count);
                        if (jokeBuffer.Count < BUFFER_SIZE)
                        {
                            bufferSlotAvailable.Set();
                        }
                    }
                }

                Thread.Sleep(rnd.Next(1000 * SOPHISTICATION));
            }
        }

        static void PrintJokeBuffer()
        {
            lock (jokeBuffer)
            {
                Console.WriteLine("Current joke buffer:");
                foreach (var (joke, comedian) in jokeBuffer)
                {
                    Console.WriteLine($"{comedian}: {joke}");
                }
            }
        }

        static string HandleClientRequest(string request)
        {
            string[] parts = request.Split(':');
            if (parts.Length == 2)
            {
                string mode = parts[0];
                string clientId = parts[1];
                return GetJoke(mode, clientId);
            }
            return "Client not supported";
        }
        static Dictionary<string, HashSet<string>> clientJokes = new Dictionary<string, HashSet<string>>(); // storing name with associated  jokes 

        static string GetJoke(string mode, string clientId)
        {
            lock (jokeBuffer)
            {
                switch (mode)
                {
                    case "NORMAL":
                        if (!clientJokes.ContainsKey(clientId))  //avoid duplication of jokes
                            clientJokes[clientId] = new HashSet<string>();

                        foreach (var joke in jokeBuffer)
                        {
                            if (!clientJokes[clientId].Contains(joke.joke))
                            {
                                clientJokes[clientId].Add(joke.joke);
                                jokeBuffer.Dequeue();
                                bufferSlotAvailable.Set();
                                return $"{joke.comedian}: {joke.joke}";
                            }
                        }
                        return "No new jokes for you!";

                    case "GREEDY":
                        List<string> greedyJokes = new List<string>();
                        while (jokeBuffer.Count > 0)
                        {
                            var (joke, comedian) = jokeBuffer.Dequeue();
                            if (!usedJokes.Contains(joke))
                            {
                                greedyJokes.Add($"{comedian}: {joke}");
                                usedJokes.Add(joke);
                            }
                        }
                        bufferSlotAvailable.Set();
                        return greedyJokes.Count > 0 ? string.Join("\n", greedyJokes) : "No new jokes available!";

                    case "FRESHJOKE":
                        if (!string.IsNullOrEmpty(lastJoke) && !usedJokes.Contains(lastJoke))
                        {
                            usedJokes.Add(lastJoke);
                            foreach (var (joke, _) in jokeBuffer)
                            {
                                if (joke == lastJoke)
                                {
                                    jokeBuffer = new Queue<(string joke, string comedian)>(jokeBuffer.Where(j => j.joke != lastJoke));
                                    break;
                                }
                            }
                            bufferSlotAvailable.Set();
                            return lastJoke;
                        }
                        return "No fresh jokes available!";

                    default:
                        return "Unknown client mode!";
                }
            }
        }
    }
}
