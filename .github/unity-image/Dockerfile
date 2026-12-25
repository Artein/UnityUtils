# The version is the one in ProjectSettings/ProjectVersion.txt. The digest fixes the exact image, because it gets the Unity login.
FROM unityci/editor:ubuntu-6000.3.20f1-base-4@sha256:1b63aa7fb365eb9a55da42194a443de0c7b134733bc7752b851876abe1ccc562
RUN mv "$(command -v unity-editor)" /usr/bin/unity-editor-original
COPY unity-editor /usr/bin/unity-editor
