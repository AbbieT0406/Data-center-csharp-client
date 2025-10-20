using Google.FlatBuffers;
using System.Net.Sockets;
using HIVE.Commons.Flatbuffers.Generated;


try
{
    //Here I set up the connection details
    string serverIP = "127.0.0.1";
    int port = 6000;

    //create a tcp client to connect to the data center
    using (TcpClient client = new TcpClient(serverIP, port))
    {
        Console.WriteLine($"Connected to data center at {serverIP}:{port}");

        //checking the stream for sending and recieving data
        using (NetworkStream stream = client.GetStream())
        {
            // Send the magic number first (4 bytes, e.g., 0x23476945), which identifies us to the data center
            uint magic = 0x23476945;
            byte[] magicBytes = BitConverter.GetBytes(magic); //coverts the magic number to bytes
            stream.Write(magicBytes, 0, magicBytes.Length); //sends the magic number to the data center

            // Build and send the robot request using a flatbuffer
            var robotRequestBuilder = new FlatBufferBuilder(256);

            //creates the robots name as a string
            var nameOffset = robotRequestBuilder.CreateString("HITHISISMYROBOT");

            // Creates a 3D bounding box to represent the robot. This represents is positionging and physical size
            var centreT = new Vec3T { X = 0, Y = 0, Z = 0 }; //central position
            var dimensionsT = new Vec3T { X = 1, Y = 1, Z = 1 }; //size of robot
            var rotationT = new Vec4T { W = 0, X = 0, Y = 0, Z = 1 }; //rotation of robot


            //build the bounding box in a flatbuffer format
            var boundingBoxOffset = BoundingBox.CreateBoundingBox(
                robotRequestBuilder, //builder
                centreT,
                dimensionsT,
                rotationT,
                false //true or false depening on wether this is a trigger volume ( a trigger volume is a volume that detects when other objects enter or exit it)
            );


            //builds the robot object
            Robot.StartRobot(robotRequestBuilder);
            Robot.AddId(robotRequestBuilder, 123UL);
            Robot.AddName(robotRequestBuilder, nameOffset);
            Robot.AddSubscription(robotRequestBuilder, (ushort)20);
            Robot.AddRate(robotRequestBuilder, SubscriptionRate.Full);
            Robot.AddBoundingBox(robotRequestBuilder, boundingBoxOffset);
            Robot.AddColour(robotRequestBuilder, 0xFF0000FF);
            var robotOffset = Robot.EndRobot(robotRequestBuilder); //finishes building the robot object


            //wraps the robot in an entity container
            var entityOffset = Entity.CreateEntity(robotRequestBuilder, EntityUnion.Robot, robotOffset.Value);
            robotRequestBuilder.Finish(entityOffset.Value);//finalizes the buffer
            byte[] robotRequestBytes = robotRequestBuilder.SizedByteArray(); //gets the raw bytes of the robot wrapped in an entity


            var builder = new FlatBufferBuilder(1024); //new builder for outer message (final container that wraps everything up)
            var dataVector = Payload.CreateDataVector(builder, robotRequestBytes); //puts the robot bytes in the payload


            //builds the payload containing the robot data
            Payload.StartPayload(builder);
            Payload.AddData(builder, dataVector);
            var payloadOffset = Payload.EndPayload(builder);

            //creates a list containing the single payload
            var payloadsVector = State.CreatePayloadVector(builder, new[] { payloadOffset });

            //Finally create the state message that contains all payloads (so if I wanted, i could send multiple different robot payloads in one message but im not using this like that just yet)
            State.StartState(builder);
            State.AddPayload(builder, payloadsVector);
            var stateOffset = State.EndState(builder);

            builder.Finish(stateOffset.Value);//finalizes the state message
            byte[] stateBytes = builder.SizedByteArray();//gets the final bytes to send

            // Send length of the message to the server so it knows how much to expect
            byte[] stateLenPrefix = BitConverter.GetBytes(stateBytes.Length);
            stream.Write(stateLenPrefix, 0, stateLenPrefix.Length);//send length first
            stream.Write(stateBytes, 0, stateBytes.Length);// Sends the actual robot data

            Console.WriteLine($"Sent {stateBytes.Length} bytes to server");
            //brief pause to let data send completely
            Thread.Sleep(100);

            // WAIT for server to process the request
            Console.WriteLine("Waiting for server response...");
            Thread.Sleep(2000); // Wait 2 seconds for processing

            // check if the data center has sent any data back
            if (stream.DataAvailable)
            {
                // reads the length prefix first first (4 bytes)
                byte[] lengthBuffer = new byte[4];
                int lengthBytesRead = 0;
                //read until we get all 4 bytes
                while (lengthBytesRead < 4)
                {
                    lengthBytesRead += stream.Read(lengthBuffer, lengthBytesRead, 4 - lengthBytesRead);
                }

                //converts the 4 bytes into an integer (tells us how much data to expect back)
                int responseLength = BitConverter.ToInt32(lengthBuffer, 0);
                Console.WriteLine($"Server response length: {responseLength} bytes");

                // reads the actual data response
                byte[] responseData = new byte[responseLength];// create buffer for the repsonse (because the network data will arrive in chunks)
                int totalBytesRead = 0;

                //loops until we recieve all the expected data
                while (totalBytesRead < responseLength)
                {
                    int bytesRead = stream.Read(responseData, totalBytesRead, responseLength - totalBytesRead);
                    if (bytesRead == 0) break; // Connection closes
                    totalBytesRead += bytesRead;
                    Console.WriteLine($"Read {bytesRead} bytes (total: {totalBytesRead}/{responseLength})");
                }

                Console.WriteLine($"COMPLETE: Received {totalBytesRead} bytes from server");

                Console.WriteLine($"COMPLETE: Received {totalBytesRead} bytes from server");

                // DEBUG: Print the hex and ascii in a readable format
                Console.WriteLine("=== RAW RESPONSE DATA ===");
                Console.WriteLine($"Hex: {BitConverter.ToString(responseData, 0, Math.Min(totalBytesRead, 100))}..."); // First 100 bytes
                Console.WriteLine($"As ASCII: {System.Text.Encoding.ASCII.GetString(responseData, 0, Math.Min(totalBytesRead, 100))}...");

                   //trying to parse the recieved data in a more structured format
                try
                {
                    // Try to parse as a State message
                    var byteBuffer = new ByteBuffer(responseData);
                    var state = State.GetRootAsState(byteBuffer);

                    Console.WriteLine($"Successfully parsed as State with {state.PayloadLength} payload(s)");

                    //loops through each payload in the state message (in this scenario atm there is only 1 payload, uless you change the subscription to (ushort) 1000)
                    for (int i = 0; i < state.PayloadLength; i++)
                    {
                        var payload = state.Payload(i);
                        if (payload.HasValue)
                        {

                            //extracts the data from the payload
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

                                // Try to parse the payload as Entity (our robot data)
                                try
                                {
                                    var entityBuffer = new ByteBuffer(flatBufferBytes);
                                    var entity = Entity.GetRootAsEntity(entityBuffer);

                                    Console.WriteLine($"Entity type: {entity.EntityType}");


                                    //if the entitiy is actually a robot, extract and display the data
                                    if (entity.EntityType == EntityUnion.Robot)
                                    {
                                        var robot = entity.Entity_AsRobot();
                                        Console.WriteLine("*** SUCCESS: FOUND YOUR ROBOT DATA! ***");
                                        Console.WriteLine($"Robot ID: {robot.Id}");
                                        Console.WriteLine($"Robot Name: {robot.Name}");
                                        Console.WriteLine($"Subscription: {robot.Subscription}");
                                        Console.WriteLine($"Rate: {robot.Rate}");
                                        if (robot.BoundingBox.HasValue)
                                        {
                                            var bb = robot.BoundingBox.Value;
                                            Console.WriteLine("*** BOUNDING BOX DATA ***");

                                            if (bb.Centre.HasValue)
                                            {
                                                var centre = bb.Centre.Value;
                                                Console.WriteLine($"  Centre: X={centre.X}, Y={centre.Y}, Z={centre.Z}");
                                            }

                                            if (bb.Dimensions.HasValue)
                                            {
                                                var dim = bb.Dimensions.Value;
                                                Console.WriteLine($"  Dimensions: Width={dim.X}, Height={dim.Y}, Depth={dim.Z}");
                                            }

                                            if (bb.Rotation.HasValue)
                                            {
                                                var rot = bb.Rotation.Value;
                                                Console.WriteLine($"  Rotation: W={rot.W}, X={rot.X}, Y={rot.Y}, Z={rot.Z}");
                                            }

                                            Console.WriteLine($"  Is Trigger: {bb.Ellipsoid}");
                                        }
                                        else
                                        {
                                            Console.WriteLine("*** NO BOUNDING BOX DATA FOUND ***");
                                        }
                                    }
                                    else
                                    {
                                        Console.WriteLine($"Entity is not a Robot, it's: {entity.EntityType}");
                                    }
                                }
                                catch (Exception entityEx)
                                {
                                    Console.WriteLine($"Could not parse payload as Entity: {entityEx.Message}");

                                    
                                    Console.WriteLine("Trying alternative parsing...");

                                    //Does this if the parsing fails, parses as a direct robot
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

                    // Try parsing as direct Entity if state parsing has failed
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


            //sets upa pulse to keep the coneection to the data ceter alive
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

// Exception handling for connection issues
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



