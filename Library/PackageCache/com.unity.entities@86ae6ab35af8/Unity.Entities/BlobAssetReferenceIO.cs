using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities.Serialization;

namespace Unity.Entities
{
    /// <summary>
    /// Reads and writes <see cref="BlobAssetReference{T}"/> instances to binary readers, writers and files.
    /// </summary>
    /// <typeparam name="T">The struct data type defining the data structure of the blob asset.</typeparam>
    public static unsafe class BlobAssetReferenceIO<T> where T : unmanaged
    {
        /// <summary>
        /// Reads bytes from a binary reader, validates the expected serialized version, and deserializes them into a new blob asset.
        /// </summary>
        /// <param name="binaryReader">The reader for the blob data path</param>
        /// <param name="version">Expected version number of the blob data.</param>
        /// <param name="result">The resulting BlobAssetReference if the data was read successful.</param>
        /// <typeparam name="U">The type of binary reader</typeparam>
        /// <returns>True if the data was successfully read, false otherwise</returns>
        public static bool TryRead<U>(U binaryReader, int version, out BlobAssetReference<T> result)
        where U : BinaryReader
        {
            var storedVersion = binaryReader.ReadInt();
            if (storedVersion != version)
            {
                result = default;
                return false;
            }
            result = binaryReader.Read<T>();
            return true;
        }

        /// <summary>
        /// Reads bytes from a fileName, validates the expected serialized version, and deserializes them into a new blob asset.
        /// </summary>
        /// <param name="path">The path of the blob data to read.</param>
        /// <param name="version">Expected version number of the blob data.</param>
        /// <param name="result">The resulting BlobAssetReference if the data was read successful.</param>
        /// <returns>A bool if the read was successful or not.</returns>
        public static bool TryRead(string path, int version, out BlobAssetReference<T> result)
        {
            if (string.IsNullOrEmpty(path))
            {
                result = default;
                return false;
            }
            using (var binaryReader = new StreamBinaryReader(path, UnsafeUtility.SizeOf<T>() + sizeof(int)))
            {
                return TryRead(binaryReader, version, out result);
            }
        }

        /// <summary>
        /// Reads bytes from a buffer, validates the expected serialized version, and deserializes them into a new blob asset.
        /// The returned blob reuses the data from the passed in pointer and is only valid as long as the buffer stays allocated.
        /// Also the returned blob asset reference can not be disposed.
        /// </summary>
        /// <param name="data">A pointer to the buffer containing the serialized blob data.</param>
        /// <param name="size">Size in bytes of the buffer containing the serialized blob data.</param>
        /// <param name="version">Expected version number of the blob data.</param>
        /// <param name="result">The resulting BlobAssetReference if the data was read successful.</param>

        /// <summary>
        /// Writes the blob data to a path with serialized version.
        /// </summary>
        /// <param name="writer">The binary writer to write the blob with.</param>
        /// <param name="builder">The BlobBuilder containing the blob to write.</param>
        /// <param name="version">Serialized version number of the blob data.</param>
        /// <typeparam name="U">The type of binary writer</typeparam>
        public static void Write<U>(U writer, BlobBuilder builder, int version)
        where U : BinaryWriter
        {
            using (var asset = builder.CreateBlobAssetReference<T>(Allocator.TempJob))
            {
                writer.ImHexWrite<int>("BlobVersion");
                writer.Write(version);
                writer.ImHexWrite<BlobAssetReference<T>>("Asset");
                writer.Write(asset);
            }
        }

        /// <summary>
        /// Writes the blob data to a path with serialized version.
        /// </summary>
        /// <param name="builder">The BlobBuilder containing the blob to write.</param>
        /// <param name="path">The path to write the blob data.</param>
        /// <param name="version">Serialized version number of the blob data.</param>
        public static void Write(BlobBuilder builder, string path, int version)
        {
            using (var writer = new StreamBinaryWriter(path))
            {
                Write(writer, builder, version);
            }
        }

        /// <summary>
    }
}
