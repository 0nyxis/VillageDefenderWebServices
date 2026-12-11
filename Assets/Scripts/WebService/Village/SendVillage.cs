using NUnit.Framework;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SendVillage : MonoBehaviour
{
    [SerializeField]
    TMP_InputField idInput;

    [SerializeField]
    TMP_InputField nicknameInput;


    public List<string> GetSendInfoVillage()
    {
        if (!idInput.Equals(string.Empty) && !nicknameInput.Equals(string.Empty))
        {
            List<string> strings = new();

            strings.Add(idInput.text);
            strings.Add(nicknameInput.text);

            return strings;
        }
        else
        {
            return null;
        }
    }
}
