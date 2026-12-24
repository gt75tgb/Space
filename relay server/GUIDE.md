# How to play with friends using a code

One PC runs a small program, the **relay server**. The host gets a code from it, and friends type that code to join.

**Only the PC that runs the server needs open ports.** The host and the friends open nothing.

Everybody needs the newest version of the game. Older ones don't know codes.

## Part 1: Set up the server (only once)

Do this on the PC that will run the server.

**1. Install the .NET 10 SDK** from [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).

**2. Open the ports in the Windows firewall.** Right-click the Start button, choose **Terminal (Admin)**, and paste these two lines:

```powershell
New-NetFirewallRule -DisplayName "Space relay codes" -Direction Inbound -Protocol TCP -LocalPort 9998 -Action Allow
New-NetFirewallRule -DisplayName "Space relay game" -Direction Inbound -Protocol UDP -LocalPort 10000-10159 -Action Allow
```

**3. Find this PC's home address.** Start the game. It is on the right side of the start page, under "In the same home or Wi-Fi", for example `192.168.1.9`.

**4. Open the ports in your modem or router.** Open its settings page in a browser. The address is often `192.168.1.1` or `192.168.0.1`, or on a sticker on the device. Look for **Port forwarding** (also called NAT or Virtual server), and add these two rules:

| Protocol | Ports | Send to |
|---|---|---|
| TCP | 9998 | The home address from step 3 |
| UDP | 10000–10159 | The home address from step 3 |

Use the same port numbers if it asks for both outside and inside ports. If you have a modem and a separate router, the ports may have to be opened in both.

## Part 2: Every time you play

**1. Start the server.** Open the `relay server` folder, right-click an empty place, choose **Open in Terminal**, and type:

```
dotnet run
```

Wait for `The relay is running`. Leave the window open while you play. If Windows asks about the firewall, press **Allow**.

**2. Everybody types the server's address** into **Server for codes** on the start page of the game:

| Who | Types |
|---|---|
| The PC that runs the server | `127.0.0.1` |
| Somebody in the same home | The server PC's home address, such as `192.168.1.9` |
| A friend somewhere else | The server PC's internet address. Its start page shows it under "Over the internet" |

The game remembers it, so next time you only need to change it if the address has changed.

**3. The host presses Host** and sends the code from the lobby to the friends.

**4. The friends type the code** into "Code or IP address (to join)" and press **Join**.

## If it doesn't work

| Problem | Try this |
|---|---|
| The host gets no code | Is the server window still open? Is the address in "Server for codes" right? |
| It works at home, but not for friends elsewhere | Check the two rules in the router. The PC's home address may also have changed since you made them |
| The friend's game says that the server doesn't answer | TCP 9998 is closed, or the internet address has changed. Look at it again on the start page |
| The code is accepted, but joining fails | UDP 10000–10159 is closed, in the router or in the Windows firewall |
| You pressed Cancel when Windows asked about the firewall | Search for "Allow an app through Windows Firewall" in the Start menu, and tick both boxes for `relay` |
| The router doesn't accept so many ports | UDP 10000–10007 is enough for one party |
| Everything is open, and it still doesn't work | Compare the internet address in the game with the one on your router's settings page (WAN or Internet). If they are different, your provider shares one address between many homes. Ask them for a public IP address, or use a rented server |

Test it with a friend who is somewhere else. From your own home, the internet address often doesn't work even when everything is right.

## With a rented server

Then nobody opens ports at home, and no PC has to stay on. Skip Part 1 and step 1 of Part 2, and everybody types the rented server's address. How to set one up is in the [README](README.md#put-it-on-a-rented-server).
