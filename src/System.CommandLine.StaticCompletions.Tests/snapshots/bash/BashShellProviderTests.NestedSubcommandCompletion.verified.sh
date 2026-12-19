#!/usr/bin/env bash

_mycommand() {

    COMPREPLY=()
    local line quote='' word='' prefix='' open='' char index label_index word_present=false
    local prev=''
    local -a completion_labels=() completion_values=()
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
    
    completion_labels=('subcommand')
    completion_values=('subcommand')
    
    if [[ $COMP_CWORD == "1" ]]; then
        for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi; COMPREPLY+=("$completion"); done
        local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
        return
    fi
    
    case ${COMP_WORDS[1]} in
        (subcommand)
            _mycommand_subcommand 2
            return
            ;;
            
    esac
    
    for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi; COMPREPLY+=("$completion"); done
    local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
}

_mycommand_subcommand() {

    COMPREPLY=()
    local line quote='' word='' prefix='' open='' char index label_index word_present=false
    local prev=''
    local -a completion_labels=() completion_values=()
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
    
    completion_labels=('nested')
    completion_values=('nested')
    
    if [[ $COMP_CWORD == "$1" ]]; then
        for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi; COMPREPLY+=("$completion"); done
        local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
        return
    fi
    
    case ${COMP_WORDS[$1]} in
        (nested)
            _mycommand_subcommand_nested $(($1+1))
            return
            ;;
            
    esac
    
    for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi; COMPREPLY+=("$completion"); done
    local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
}

_mycommand_subcommand_nested() {

    COMPREPLY=()
    local line quote='' word='' prefix='' open='' char index label_index word_present=false
    local prev=''
    local -a completion_labels=() completion_values=()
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
    
    completion_labels=()
    completion_values=()
    
    if [[ $COMP_CWORD == "$1" ]]; then
        for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi; COMPREPLY+=("$completion"); done
        local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
        return
    fi
    
    for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi; COMPREPLY+=("$completion"); done
    local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
}



complete -F _mycommand mycommand