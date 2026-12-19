_dotnet_bash_complete()
{
    local fullpath=$(type -p "${COMP_WORDS[0]}")
    local completions=$(DOTNET_SUGGEST_SHELL=bash dotnet-suggest get --executable "${fullpath}" --position "${COMP_POINT}" -- "${COMP_LINE}")

    local completion line quote='' word='' prefix='' open='' char index prev='' word_present=false
    COMPREPLY=()

    # Readline replaces only the text after the last unquoted COMP_WORDBREAKS character, such as ':' or '=', or
    # after an open quote; bash keeps a '@' or '$' break in the replaced text. Decode the kept text into $prefix.
    line=${COMP_LINE:0:COMP_POINT}
    for ((index = 0; index < ${#line}; index++)); do
        char=${line:index:1}
        if [[ $quote == "'" ]]; then
            if [[ $char == "'" ]]; then quote=''; else word+=$char; fi
            word_present=true
        elif [[ $char == '\' && $((index + 1)) -lt ${#line} && ( -z $quote || ${line:index+1:1} == [\"\\\$\`] ) ]]; then
            index=$((index + 1))
            word+=${line:index:1}
            word_present=true
        elif [[ $char == "$quote" ]]; then
            quote=''
        elif [[ -n $quote ]]; then
            word+=$char
            word_present=true
        elif [[ $char == "'" || $char == '"' ]]; then
            quote=$char
            open=$word
            word_present=true
        elif [[ $char == [[:space:]] ]]; then
            [[ $word_present == true ]] && prev=$word
            word=''
            prefix=''
            word_present=false
        else
            [[ $char == [\$@] && $COMP_WORDBREAKS == *"$char"* ]] && prefix=$word
            word+=$char
            word_present=true
            [[ $char != [\$@] && $COMP_WORDBREAKS == *"$char"* ]] && prefix=$word
        fi
    done
    [[ -n $quote ]] && prefix=$open

    # The application matched the label; the returned insertion text can differ. Insert only the text after $prefix.
    while IFS= read -r completion; do
        if [[ $completion == "$prefix"?* ]]; then
            completion=${completion#"$prefix"}
            if [[ $quote == "'" ]]; then
                completion=${completion//\'/"'\\''"}
            elif [[ $quote == '"' ]]; then
                local escaped='' character bang
                printf -v bang '%b' '\042\047!\047\042'
                for ((index = 0; index < ${#completion}; index++)); do
                    character=${completion:index:1}
                    case $character in
                        '\'|'"'|'$'|'`') escaped+="\\$character";;
                        '!' ) escaped+=$bang;;
                        *) escaped+=$character;;
                    esac
                done
                completion=$escaped
            elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then
                completion=${completion//\'/"'\\''"}
                completion="'$completion'"
            fi
            # Readline elides a leading quote matching the open quote.
            if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi
            # Readline does not close the quote when the inserted text already ends with the quote character.
            if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi
            COMPREPLY+=("$completion")
        fi
    done <<< "$completions"
}

_dotnet_bash_register_complete()
{
    if command -v dotnet-suggest &>/dev/null; then
        local IFS=$'\n'
        complete -F _dotnet_bash_complete $(dotnet-suggest list)
    fi
}

_dotnet_bash_register_complete
export DOTNET_SUGGEST_SCRIPT_VERSION="1.0.5"
