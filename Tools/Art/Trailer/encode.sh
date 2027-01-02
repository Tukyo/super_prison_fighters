# The frames and the sound of one filmed clip become a 1920x1080 video at 50 frames a second. film.sh does this by itself:
#
#   bash Tools/Art/Trailer/encode.sh Gore_AK
#
# Pixels stay sharp because every size the clips are filmed at fits into 1920x1080 a whole number of times.
S=$(pwd -W)/Tools/Output/Trailer; mkdir -p $S/Clips
out=$S/Clips/$1.mp4; number=1
while [ -e "$out" ]; do out=$S/Clips/$1_$(printf %02d $number).mp4; number=$((number + 1)); done
ffmpeg -v error -y -framerate 50 -i "$S/Frames/$1/%04d.png" -i "$S/Frames/$1.wav" -vf "scale=1920:1080:flags=neighbor,format=yuv420p" -r 50 -c:v libx264 -crf 14 -preset medium -c:a aac -b:a 256k -movflags +faststart -shortest "$out" && echo "made $out"
