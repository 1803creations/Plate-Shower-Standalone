using System;
using GTA;
using GTA.Math;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using GTA.Native;

public class PlateShower : Script
{
    private bool active = true;
    private DateTime lastToggle = DateTime.Now;
    private string topPlate = "";
    private string bottomPlate = "";

    // Fixed position on bottom right of screen
    private readonly float baseX = 0.78f;  // Base X position
    private readonly float baseY = 0.78f;  // Y position (bottom)

    public PlateShower()
    {
        Tick += OnTick;
        Interval = 10;

        GTA.UI.Notification.PostTicker("~b~PlateShower~s~ loaded. Press ~y~F5~s~ to toggle", false);
    }

    private bool AreHeadingsClose(float h1, float h2, float separation)
    {
        var diff = Math.Abs(h1 - h2);
        if (diff < separation)
            return true;
        if (Math.Abs(diff - 360) < separation)
            return true;
        return false;
    }

    private void OnTick(object sender, EventArgs e)
    {
        // Toggle with F5 key
        if (Game.IsKeyPressed(Keys.F5) && (DateTime.Now - lastToggle).TotalMilliseconds > 500)
        {
            active = !active;
            GTA.UI.Notification.PostTicker("PlateShower ~b~" + (active ? "activated" : "deactivated"), false);
            lastToggle = DateTime.Now;
        }

        if (!active)
        {
            topPlate = "";
            bottomPlate = "";
            return;
        }

        Ped player = Game.Player.Character;

        if (!player.IsInVehicle())
        {
            topPlate = "";
            bottomPlate = "";
            return;
        }

        Vehicle playerVeh = player.CurrentVehicle;
        Vector3 vehPos = playerVeh.Position;

        const float searchDist = 40.0f;
        Vehicle[] vehicles = World.GetAllVehicles();

        // Store all nearby vehicles in front
        List<Vehicle> nearbyVehicles = new List<Vehicle>();

        for (int i = 0; i < vehicles.Length; i++)
        {
            if (vehicles[i] != playerVeh && vehicles[i].Model.IsCar)
            {
                Vector3 targetPos = vehicles[i].Position;
                Vector3 direction = targetPos - vehPos;
                direction.Normalize();

                float vehDirection = (float)(Math.Atan2(direction.Y, direction.X) * (180.0f / Math.PI));
                float myHeading = (player.Heading + 90.0f) % 360;

                bool close = AreHeadingsClose(vehDirection, myHeading, 30.0f);

                if (close)
                {
                    float dist = Vector3.Distance(player.Position, targetPos);
                    if (dist < searchDist)
                    {
                        nearbyVehicles.Add(vehicles[i]);
                    }
                }
            }
        }

        // Sort by distance and get top 2
        nearbyVehicles.Sort((v1, v2) =>
            Vector3.Distance(player.Position, v1.Position).CompareTo(
            Vector3.Distance(player.Position, v2.Position)));

        if (nearbyVehicles.Count > 0)
        {
            // Top vehicle - just the plate
            string plate1 = nearbyVehicles[0].Mods.LicensePlate;
            if (string.IsNullOrEmpty(plate1) || plate1.Contains("?"))
            {
                plate1 = "NO PLATE";
            }
            topPlate = plate1;
        }
        else
        {
            topPlate = "";
        }

        if (nearbyVehicles.Count > 1)
        {
            // Bottom vehicle - just the plate
            string plate2 = nearbyVehicles[1].Mods.LicensePlate;
            if (string.IsNullOrEmpty(plate2) || plate2.Contains("?"))
            {
                plate2 = "NO PLATE";
            }
            bottomPlate = plate2;
        }
        else
        {
            bottomPlate = "";
        }

        // Draw the display
        DrawPlateDisplay();
    }

    private void DrawPlateDisplay()
    {
        float currentY = baseY;

        // Narrower box - only needs to fit ~10 characters
        float boxWidth = 0.12f;
        float boxHeight = 0.10f;

        // Move box more to the right
        float adjustedBaseX = baseX + 0.10f; // Shift right for box
        float boxLeftEdge = adjustedBaseX - (boxWidth / 2); // Left edge of the box
        float textX = boxLeftEdge + 0.06f; // Increased padding from left edge (was 0.02f)

        // Draw single main background
        Function.Call(Hash.DRAW_RECT,
            adjustedBaseX + (boxWidth / 2),
            baseY + (boxHeight / 2),
            boxWidth,
            boxHeight,
            30, 30, 30, 230); // Dark gray background

        if (!string.IsNullOrEmpty(topPlate))
        {
            // Draw top plate text - moved down for padding
            DrawText(topPlate, textX, currentY - 0.005f, 0.45f, Color.White, false);
            currentY += 0.04f; // Space between plates
        }

        if (!string.IsNullOrEmpty(bottomPlate))
        {
            // Draw bottom plate text
            DrawText(bottomPlate, textX, currentY, 0.45f, Color.White, false);
        }
        else if (string.IsNullOrEmpty(topPlate))
        {
            // Show "No vehicles" message
            DrawText("No vehicles", textX, baseY + 0.02f, 0.35f, Color.White, false);
        }
    }
    private void DrawText(string text, float x, float y, float scale, Color color, bool center)
    {
        Function.Call(Hash.SET_TEXT_FONT, 0);
        Function.Call(Hash.SET_TEXT_SCALE, scale, scale);
        Function.Call(Hash.SET_TEXT_COLOUR, color.R, color.G, color.B, color.A);
        Function.Call(Hash.SET_TEXT_WRAP, 0.0f, 1.0f);
        Function.Call(Hash.SET_TEXT_CENTRE, center ? 1 : 0);
        Function.Call(Hash.SET_TEXT_DROPSHADOW, 0, 0, 0, 0, 0);
        Function.Call(Hash.SET_TEXT_EDGE, 1, 0, 0, 0, 205);
        Function.Call((Hash)0x25FBB336DF1804CB, "STRING"); // _SET_TEXT_ENTRY
        Function.Call((Hash)0x6C188BE134E074AA, text); // _ADD_TEXT_COMPONENT_STRING
        Function.Call((Hash)0xCD015E5BB0D96A57, x, y); // _DRAW_TEXT
    }
}