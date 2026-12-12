#!/bin/bash

set -e

echo "Cleaning Android build outputs..."

rm -rf bin obj

echo "Restoring dependencies..."

dotnet restore Android.csproj

echo "Publishing Android APK..."

dotnet publish Android.csproj \
    -c Release \
    -f net9.0-android

APK="bin/Release/net9.0-android/publish/com.jviscoding.myfirstgame-Signed.apk"

if [ ! -f "$APK" ]; then
    echo "APK not found!"
    exit 1
fi

echo "Installing APK..."

adb install -r "$APK"

echo "Build and installation completed!"