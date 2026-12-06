#!/usr/bin/env bash
# CE-4761 (DESIGN_Training_Data_And_Rules §37 WA-3 / §38): publish the instructor web app where the editor finds it by convention.
# The editor serves <repo>/artifacts/training-web/wwwroot when HROT_TRAINING_HTTP_PORT is set (HROT_TRAINING_WEBROOT overrides the folder). Never part of the ordinary build.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet publish Hrot/Subsystems/Training/Hrot.Training.Web -c Release -o artifacts/training-web
echo "published to artifacts/training-web/wwwroot"
