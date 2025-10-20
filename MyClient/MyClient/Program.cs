//using Google.FlatBuffers;
//using System.Net.Sockets;
//using System.Text;
//using HIVE.Commons.Flatbuffers.Generated;

//// Utility methods
//void SendRobotData(NetworkStream stream, string robotName = null, ulong? robotId = null)
//{
//    try
//    {
//        var builder = new FlatBufferBuilder(512);
//        var nameOffset = builder.CreateString(robotName ?? $"ROBOT_{DateTime.Now:HHmmss}");

//        // Create bounding box
//        var centreT = new Vec3T { X = 0.0f, Y = 0.0f, Z = 0.0f };
//        var dimensionsT = new Vec3T { X = 1.0f, Y = 1.0f, Z = 1.0f };
//        var rotationT = new Vec4T { W = 1.0f, X = 0.0f, Y = 0.0f, Z = 0.0f };

//        var boundingBoxOffset = BoundingBox.CreateBoundingBox(
//            builder,
//            centreT,
//            dimensionsT,
//            rotationT,
//            false
//        );

//        // Build Robot
//        Robot.StartRobot(builder);
//        Robot.AddId(builder, robotId ?? (ulong)DateTime.Now.Ticks);
//        Robot.AddName(builder, nameOffset);
//        Robot.AddSubscription(builder, 1);
//        Robot.AddRate(builder, SubscriptionRate.Full);
//        Robot.AddBoundingBox(builder, boundingBoxOffset);
//        Robot.AddColour(builder, 0xFF0000FF);
//        var robotOffset = Robot.EndRobot(builder);

//        builder.Finish(robotOffset.Value);
//        byte[] robotBytes = builder.SizedByteArray();

//        byte[] lenPrefix = BitConverter.GetBytes(robotBytes.Length);
//        if (BitConverter.IsLittleEndian) Array.Reverse(lenPrefix);
//        stream.Write(lenPrefix, 0, lenPrefix.Length);
//        stream.Write(robotBytes, 0, robotBytes.Length);

//        Console.WriteLine($"✅ Sent robot: {robotName ?? "AutoGen"} (ID: {robotId ?? (ulong)DateTime.Now.Ticks}, Size: {robotBytes.Length} bytes)");
//    }
//    catch (Exception ex)
//    {
//        Console.WriteLine($"❌ Send failed: {ex.Message}");
//    }
//}

//void ReadAndProcessResponse(NetworkStream stream)
//{
//    try
//    {
//        if (stream.DataAvailable && stream.DataAvailable)
//        {
//            // Read length
//            byte[] lenBuf = new byte[4];
//            stream.Read(lenBuf, 0, 4);

//            if (BitConverter.IsLittleEndian) Array.Reverse(lenBuf);
//            int responseLen = BitConverter.ToInt32(lenBuf, 0);

//            Console.WriteLine($"📥 Server response: {responseLen} bytes");

//            // Read the data
//            byte[] data = new byte[responseLen];
//            int totalRead = 0;

//            while (totalRead < responseLen)
//            {
//                int read = stream.Read(data, totalRead, responseLen - totalRead);
//                if (read == 0) break;
//                totalRead += read;
//            }

//            Console.WriteLine($"✅ Received {totalRead}/{responseLen} bytes");
//            ParseResponseData(data, totalRead);
//        }
//    }
//    catch (Exception ex)
//    {
//        Console.WriteLine($"❌ Error reading response: {ex.Message}");
//    }
//}

//void ParseResponseData(byte[] data, int length)
//{
//    Console.WriteLine("=== PARSING RESPONSE ===");
//    Console.WriteLine($"Hex: {BitConverter.ToString(data, 0, Math.Min(length, 64))}...");

//    // Try as Robot first
//    try
//    {
//        var buffer = new ByteBuffer(data);
//        var robot = Robot.GetRootAsRobot(buffer);
//        Console.WriteLine("*** 🤖 ROBOT DATA RECEIVED ***");
//        PrintRobotData(robot);
//        return;
//    }
//    catch { }

//    // Try as Entity
//    try
//    {
//        var buffer = new ByteBuffer(data);
//        var entity = Entity.GetRootAsEntity(buffer);
//        Console.WriteLine($"*** 📦 ENTITY RECEIVED: {entity.EntityType} ***");

//        if (entity.EntityType == EntityUnion.Robot)
//        {
//            var robot = entity.Entity_AsRobot();
//            PrintRobotData(robot);
//        }
//        return;
//    }
//    catch { }

//    // Try as State
//    try
//    {
//        var buffer = new ByteBuffer(data);
//        var state = State.GetRootAsState(buffer);
//        Console.WriteLine($"*** 🗂️ STATE RECEIVED: {state.PayloadLength} payloads ***");

//        for (int i = 0; i < state.PayloadLength; i++)
//        {
//            var payload = state.Payload(i);
//            if (payload.HasValue && payload.Value.DataLength > 0)
//            {
//                Console.WriteLine($"📭 Payload {i}: {payload.Value.DataLength} bytes");
//                var payloadData = new byte[payload.Value.DataLength];
//                for (int j = 0; j < payload.Value.DataLength; j++)
//                {
//                    payloadData[j] = payload.Value.Data(j);
//                }
//                ParseResponseData(payloadData, payloadData.Length);
//            }
//        }
//        return;
//    }
//    catch { }

//    // Final fallback
//    Console.WriteLine("=== 📄 RAW RESPONSE ===");
//    string asString = Encoding.UTF8.GetString(data, 0, length);
//    Console.WriteLine($"As string: {(asString.Length > 100 ? asString.Substring(0, 100) + "..." : asString)}");
//}

//void PrintRobotData(Robot robot)
//{
//    Console.WriteLine("┌──────────────────────────────┐");
//    Console.WriteLine("│           ROBOT DATA          │");
//    Console.WriteLine("└──────────────────────────────┘");
//    Console.WriteLine($"   ID: {robot.Id}");
//    Console.WriteLine($"   Name: {robot.Name}");
//    Console.WriteLine($"   Subscription: {robot.Subscription}");
//    Console.WriteLine($"   Rate: {robot.Rate}");
//    Console.WriteLine($"   Color: 0x{robot.Colour:X8}");

//    if (robot.BoundingBox.HasValue)
//    {
//        var bb = robot.BoundingBox.Value;
//        Console.WriteLine($"   Bounding Box:");
//        if (bb.Centre.HasValue)
//            Console.WriteLine($"     Centre: ({bb.Centre.Value.X}, {bb.Centre.Value.Y}, {bb.Centre.Value.Z})");
//        if (bb.Dimensions.HasValue)
//            Console.WriteLine($"     Dimensions: ({bb.Dimensions.Value.X}, {bb.Dimensions.Value.Y}, {bb.Dimensions.Value.Z})");
//    }
//    Console.WriteLine();
//}

//void SendMagicNumber(NetworkStream stream)
//{
//    uint magic = 0x23476945;
//    byte[] magicBytes = BitConverter.GetBytes(magic);
//    if (BitConverter.IsLittleEndian) Array.Reverse(magicBytes);
//    stream.Write(magicBytes, 0, magicBytes.Length);
//    Console.WriteLine($"🔮 Sent magic number: 0x{magic:X8}");
//}

//// Main application
//try
//{
//    string serverIP = "127.0.0.1";
//    int port = 6000;

//    Console.WriteLine("🚀 Connecting to data center...");

//    using (TcpClient client = new TcpClient(serverIP, port))
//    {
//        Console.WriteLine($"✅ Connected to {serverIP}:{port}");

//        using (NetworkStream stream = client.GetStream())
//        {
//            // 1. Send magic number to initialize connection
//            SendMagicNumber(stream);
//            Thread.Sleep(100);

//            // 2. Send initial robot data
//            Console.WriteLine("\n📤 Sending initial robot data...");
//            SendRobotData(stream, "HIVE_ROBOT_001", 123UL);

//            // 3. Brief wait for any immediate response
//            Thread.Sleep(2000);
//            ReadAndProcessResponse(stream);

//            Console.WriteLine("\n💡 Server Behavior Summary:");
//            Console.WriteLine("   • Accepts connections ✅");
//            Console.WriteLine("   • Receives robot data ✅");
//            Console.WriteLine("   • No echo/response ❌ (This is normal)");
//            Console.WriteLine("   • Check data center UI for your robots");

//            // 4. Interactive mode
//            Console.WriteLine("\n🎮 INTERACTIVE MODE");
//            Console.WriteLine("Commands:");
//            Console.WriteLine("  s - Send new robot");
//            Console.WriteLine("  c - Send custom robot");
//            Console.WriteLine("  r - Check for responses");
//            Console.WriteLine("  m - Send magic number again");
//            Console.WriteLine("  q - Quit");

//            // Background listener for spontaneous server messages
//            var listenTimer = new System.Timers.Timer(500);
//            listenTimer.Elapsed += (s, e) =>
//            {
//                if (stream.DataAvailable)
//                {
//                    Console.WriteLine("\n🔔 Server initiated message:");
//                    ReadAndProcessResponse(stream);
//                }
//            };
//            listenTimer.Start();

//            // Command loop
//            while (true)
//            {
//                if (Console.KeyAvailable)
//                {
//                    var key = Console.ReadKey(true);

//                    switch (key.Key)
//                    {
//                        case ConsoleKey.Q:
//                            Console.WriteLine("👋 Closing connection...");
//                            listenTimer.Stop();
//                            return;

//                        case ConsoleKey.S:
//                            SendRobotData(stream);
//                            Thread.Sleep(100);
//                            ReadAndProcessResponse(stream);
//                            break;

//                        case ConsoleKey.C:
//                            Console.Write("Enter robot name: ");
//                            string name = Console.ReadLine();
//                            Console.Write("Enter robot ID: ");
//                            if (ulong.TryParse(Console.ReadLine(), out ulong id))
//                            {
//                                SendRobotData(stream, name, id);
//                            }
//                            else
//                            {
//                                SendRobotData(stream, name);
//                            }
//                            Thread.Sleep(100);
//                            ReadAndProcessResponse(stream);
//                            break;

//                        case ConsoleKey.R:
//                            Console.WriteLine("🔍 Checking for responses...");
//                            ReadAndProcessResponse(stream);
//                            break;

//                        case ConsoleKey.M:
//                            SendMagicNumber(stream);
//                            break;
//                    }
//                }

//                Thread.Sleep(50);
//            }
//        }
//    }
//}
//catch (SocketException ex)
//{
//    Console.WriteLine($"🌐 Connection failed: {ex.Message}");
//    Console.WriteLine("Check if:");
//    Console.WriteLine("  1. Server is running");
//    Console.WriteLine("  2. IP and port are correct");
//    Console.WriteLine("  3. Firewall allows the connection");
//}
//catch (Exception ex)
//{
//    Console.WriteLine($"💥 Unexpected error: {ex.Message}");
//}

//Console.WriteLine("Press any key to exit...");
//Console.ReadKey();


using Google.FlatBuffers;
using System.Net.Sockets;
using HIVE.Commons.Flatbuffers.Generated;


try
{
    string serverIP = "127.0.0.1";
    int port = 6000;
    using (TcpClient client = new TcpClient(serverIP, port))
    {
        Console.WriteLine($"Connected to data center at {serverIP}:{port}");
        using (NetworkStream stream = client.GetStream())
        {
            // Send the magic number first (4 bytes, e.g., 0x23476945)
            uint magic = 0x23476945;
            byte[] magicBytes = BitConverter.GetBytes(magic);
            //if (BitConverter.IsLittleEndian) Array.Reverse(magicBytes);
            stream.Write(magicBytes, 0, magicBytes.Length);

            // Build and send the robot request
            var robotRequestBuilder = new FlatBufferBuilder(256);

            // Add required string fields
            var nameOffset = robotRequestBuilder.CreateString("HITHISISMYROBOT");

            // Build a bounding box (example values, adjust as needed)
            var centreT = new Vec3T { X = 0, Y = 0, Z = 0 };
            var dimensionsT = new Vec3T { X = 1, Y = 1, Z = 1 };
            var rotationT = new Vec4T { W = 0, X = 0, Y = 0, Z = 1 };

            var boundingBoxOffset = BoundingBox.CreateBoundingBox(
                robotRequestBuilder,
                centreT,
                dimensionsT,
                rotationT,
                false
            );


            Robot.StartRobot(robotRequestBuilder);
            Robot.AddId(robotRequestBuilder, 123UL);
            Robot.AddName(robotRequestBuilder, nameOffset);
            Robot.AddSubscription(robotRequestBuilder, (ushort)20);
            Robot.AddRate(robotRequestBuilder, SubscriptionRate.Full);
            Robot.AddBoundingBox(robotRequestBuilder, boundingBoxOffset);
            Robot.AddColour(robotRequestBuilder, 0xFF0000FF);
            var robotOffset = Robot.EndRobot(robotRequestBuilder);

            var entityOffset = Entity.CreateEntity(robotRequestBuilder, EntityUnion.Robot, robotOffset.Value);
            robotRequestBuilder.Finish(entityOffset.Value);
            byte[] robotRequestBytes = robotRequestBuilder.SizedByteArray();


            var builder = new FlatBufferBuilder(1024);
            var dataVector = Payload.CreateDataVector(builder, robotRequestBytes);

            Payload.StartPayload(builder);
            Payload.AddData(builder, dataVector);
            var payloadOffset = Payload.EndPayload(builder);

            var payloadsVector = State.CreatePayloadVector(builder, new[] { payloadOffset });

            //Finally create the state that contains the payload
            State.StartState(builder);
            State.AddPayload(builder, payloadsVector);
            var stateOffset = State.EndState(builder);

            builder.Finish(stateOffset.Value);
            // Instead of sending robotRequestBytes directly, send the full State FlatBuffer message
            byte[] stateBytes = builder.SizedByteArray();

            // Send length prefix for the state message
            byte[] stateLenPrefix = BitConverter.GetBytes(stateBytes.Length);
            //if (BitConverter.IsLittleEndian) Array.Reverse(stateLenPrefix);
            stream.Write(stateLenPrefix, 0, stateLenPrefix.Length);

            // Send the actual state message
            stream.Write(stateBytes, 0, stateBytes.Length);

            Console.WriteLine($"Sent {stateBytes.Length} bytes to server");
            Thread.Sleep(100);

            // WAIT for server to process (add this)
            Console.WriteLine("Waiting for server response...");
            Thread.Sleep(2000); // Wait 2 seconds for processing

            // CHECK if data is available first
            if (stream.DataAvailable)
            {
                // READ LENGTH PREFIX first (4 bytes)
                byte[] lengthBuffer = new byte[4];
                int lengthBytesRead = 0;
                while (lengthBytesRead < 4)
                {
                    lengthBytesRead += stream.Read(lengthBuffer, lengthBytesRead, 4 - lengthBytesRead);
                }
                //////if (BitConverter.IsLittleEndian) Array.Reverse(lengthBuffer);
                //////int responseLength = BitConverter.ToInt32(lengthBuffer, 0);
                ///
                int responseLength = BitConverter.ToInt32(lengthBuffer, 0);
                Console.WriteLine($"Server response length: {responseLength} bytes");

                // READ THE ACTUAL DATA
                byte[] responseData = new byte[responseLength];
                int totalBytesRead = 0;

                while (totalBytesRead < responseLength)
                {
                    int bytesRead = stream.Read(responseData, totalBytesRead, responseLength - totalBytesRead);
                    if (bytesRead == 0) break; // Connection closed
                    totalBytesRead += bytesRead;
                    Console.WriteLine($"Read {bytesRead} bytes (total: {totalBytesRead}/{responseLength})");
                }

                Console.WriteLine($"COMPLETE: Received {totalBytesRead} bytes from server");

                Console.WriteLine($"COMPLETE: Received {totalBytesRead} bytes from server");

                // DEBUG: Print the raw bytes in a readable format
                Console.WriteLine("=== RAW RESPONSE DATA ===");
                Console.WriteLine($"Hex: {BitConverter.ToString(responseData, 0, Math.Min(totalBytesRead, 100))}..."); // First 100 bytes
                Console.WriteLine($"As ASCII: {System.Text.Encoding.ASCII.GetString(responseData, 0, Math.Min(totalBytesRead, 100))}...");

                try
                {
                    // Try to parse as State first (your expected format)
                    var byteBuffer = new ByteBuffer(responseData);
                    var state = State.GetRootAsState(byteBuffer);

                    Console.WriteLine($"Successfully parsed as State with {state.PayloadLength} payload(s)");

                    for (int i = 0; i < state.PayloadLength; i++)
                    {
                        var payload = state.Payload(i);
                        if (payload.HasValue)
                        {
                            var dataSegment = payload.Value.GetDataBytes();
                            if (dataSegment.HasValue)
                            {
                                var segment = dataSegment.Value;
                                byte[] flatBufferBytes = segment.Array != null
                                    ? segment.Array.Skip(segment.Offset).Take(segment.Count).ToArray()
                                    : Array.Empty<byte>();

                                Console.WriteLine($"=== Payload {i + 1} ===");
                                Console.WriteLine($"Payload size: {flatBufferBytes.Length} bytes");
                                Console.WriteLine($"Hex: {BitConverter.ToString(flatBufferBytes)}");
                                Console.WriteLine($"As string: {System.Text.Encoding.UTF8.GetString(flatBufferBytes)}");

                                // Try to parse the payload as Entity (your robot data)
                                try
                                {
                                    var entityBuffer = new ByteBuffer(flatBufferBytes);
                                    var entity = Entity.GetRootAsEntity(entityBuffer);

                                    Console.WriteLine($"Entity type: {entity.EntityType}");

                                    if (entity.EntityType == EntityUnion.Robot)
                                    {
                                        var robot = entity.Entity_AsRobot();
                                        Console.WriteLine("*** SUCCESS: FOUND YOUR ROBOT DATA! ***");
                                        Console.WriteLine($"Robot ID: {robot.Id}");
                                        Console.WriteLine($"Robot Name: {robot.Name}");
                                        Console.WriteLine($"Subscription: {robot.Subscription}");
                                        Console.WriteLine($"Rate: {robot.Rate}");
                                    }
                                    else
                                    {
                                        Console.WriteLine($"Entity is not a Robot, it's: {entity.EntityType}");
                                    }
                                }
                                catch (Exception entityEx)
                                {
                                    Console.WriteLine($"Could not parse payload as Entity: {entityEx.Message}");

                                    // Try other possible formats
                                    Console.WriteLine("Trying alternative parsing...");

                                    // Maybe it's a direct Robot without Entity wrapper?
                                    try
                                    {
                                        var robotBuffer = new ByteBuffer(flatBufferBytes);
                                        var robot = Robot.GetRootAsRobot(robotBuffer);
                                        Console.WriteLine("*** SUCCESS: Found direct Robot data! ***");
                                        Console.WriteLine($"Robot ID: {robot.Id}");
                                        Console.WriteLine($"Robot Name: {robot.Name}");
                                    }
                                    catch
                                    {
                                        Console.WriteLine("Not a direct Robot either");
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to parse as State: {ex.Message}");

                    // Try parsing as direct Entity
                    try
                    {
                        var entityBuffer = new ByteBuffer(responseData);
                        var entity = Entity.GetRootAsEntity(entityBuffer);
                        Console.WriteLine("*** SUCCESS: Response is a direct Entity! ***");
                        Console.WriteLine($"Entity type: {entity.EntityType}");

                        if (entity.EntityType == EntityUnion.Robot)
                        {
                            var robot = entity.Entity_AsRobot();
                            Console.WriteLine($"Robot ID: {robot.Id}");
                            Console.WriteLine($"Robot Name: {robot.Name}");
                        }
                    }
                    catch (Exception entityEx)
                    {
                        Console.WriteLine($"Not a direct Entity either: {entityEx.Message}");
                    }

                    // Try parsing as direct Robot
                    try
                    {
                        var robotBuffer = new ByteBuffer(responseData);
                        var robot = Robot.GetRootAsRobot(robotBuffer);
                        Console.WriteLine("*** SUCCESS: Response is a direct Robot! ***");
                        Console.WriteLine($"Robot ID: {robot.Id}");
                        Console.WriteLine($"Robot Name: {robot.Name}");
                    }
                    catch (Exception robotEx)
                    {
                        Console.WriteLine($"Not a direct Robot either: {robotEx.Message}");
                    }

                    // Final fallback - just show what we got
                    Console.WriteLine("=== FINAL RAW DATA ===");
                    string fullText = System.Text.Encoding.UTF8.GetString(responseData, 0, totalBytesRead);
                    Console.WriteLine($"Full response as text: {fullText}");
                }


                System.Timers.Timer pulseTimer = new System.Timers.Timer(1000);
                pulseTimer.Elapsed += (sender, e) => SendPulse(client);
                pulseTimer.Start();

                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();

                pulseTimer.Stop();
                pulseTimer.Dispose();
            }
            else
            {
                Console.WriteLine("No data available from server yet - it might still be processing");
                Console.WriteLine("Try increasing the wait time or check if your robot data format is correct");
            }

            void SendPulse(TcpClient client)
            {
                try
                {
                    if (client.Connected)
                    {
                        NetworkStream stream = client.GetStream();
                        if (stream.CanWrite)
                        {
                            uint pulseMagic = 0xDEADBEEF;
                            byte[] pulseBytes = BitConverter.GetBytes(pulseMagic);
                            //if (BitConverter.IsLittleEndian) Array.Reverse(pulseBytes);
                            stream.Write(pulseBytes, 0, pulseBytes.Length);
                            Console.WriteLine("Pulse sent");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Pulse send error: {ex.Message}");
                }
            }

        }

    }



}
catch (SocketException ex)
{
    Console.WriteLine($"Connection failed: {ex.Message}");
    Console.WriteLine($"Error code: {ex.SocketErrorCode}");
    Console.WriteLine("Check if:");
    Console.WriteLine("1. The server IP address is correct");
    Console.WriteLine("2. The server is running");
    Console.WriteLine("3. The port number is correct");
    Console.WriteLine("4. There are no firewall blocks");
}
catch (Exception ex)
{
    Console.WriteLine($"Unexpected error: {ex.Message}");
}



